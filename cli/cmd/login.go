package cmd

import (
	"crypto/rand"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"fmt"
	"io"
	"net"
	"net/http"
	"net/url"
	"os"
	"os/exec"
	"runtime"
	"strings"
	"time"

	"github.com/heimdall/cli/internal/config"
	"github.com/spf13/cobra"
)

var (
	loginServer   string
	loginIssuer   string
	loginClientID string
	loginDevice   bool
)

// oidcDiscovery holds the subset of the OIDC discovery document we need.
type oidcDiscovery struct {
	AuthorizationEndpoint       string `json:"authorization_endpoint"`
	TokenEndpoint               string `json:"token_endpoint"`
	DeviceAuthorizationEndpoint string `json:"device_authorization_endpoint"`
}

// tokenResponse holds the subset of the token endpoint response we need.
type tokenResponse struct {
	AccessToken  string `json:"access_token"`
	RefreshToken string `json:"refresh_token"`
	ExpiresIn    int    `json:"expires_in"`
	Error        string `json:"error"`
	ErrorDesc    string `json:"error_description"`
}

// deviceCodeResponse holds the device authorization response.
type deviceCodeResponse struct {
	DeviceCode      string `json:"device_code"`
	UserCode        string `json:"user_code"`
	VerificationURI string `json:"verification_uri"`
	ExpiresIn       int    `json:"expires_in"`
	Interval        int    `json:"interval"`
}

var loginCmd = &cobra.Command{
	Use:   "login",
	Short: "Authenticate with a Heimdall server",
	Long: `Authenticate using OIDC.

By default, opens a browser for PKCE authorization code flow.
Use --device for device code flow (useful for headless environments).`,
	RunE: func(cmd *cobra.Command, args []string) error {
		if loginServer == "" {
			return fmt.Errorf("--server is required")
		}
		if loginIssuer == "" {
			return fmt.Errorf("--issuer is required")
		}

		disc, err := fetchDiscovery(loginIssuer)
		if err != nil {
			return fmt.Errorf("fetching OIDC discovery: %w", err)
		}

		var tok *tokenResponse
		if loginDevice {
			tok, err = deviceCodeFlow(disc, loginClientID)
		} else {
			tok, err = pkceFlow(disc, loginClientID)
		}
		if err != nil {
			return fmt.Errorf("authentication failed: %w", err)
		}

		cfg := &config.Config{
			ServerURL: loginServer,
			Auth: config.AuthConfig{
				AccessToken:  tok.AccessToken,
				RefreshToken: tok.RefreshToken,
				ExpiresAt:    time.Now().Add(time.Duration(tok.ExpiresIn) * time.Second),
				Issuer:       loginIssuer,
			},
		}
		if err := cfg.Save(); err != nil {
			return fmt.Errorf("saving credentials: %w", err)
		}

		fmt.Fprintln(os.Stdout, "Successfully authenticated.")
		return nil
	},
}

var logoutCmd = &cobra.Command{
	Use:   "logout",
	Short: "Remove stored credentials",
	RunE: func(cmd *cobra.Command, args []string) error {
		cfg, err := config.Load()
		if err != nil {
			fmt.Fprintln(os.Stdout, "Not logged in.")
			return nil
		}
		cfg.Auth = config.AuthConfig{}
		if err := cfg.Save(); err != nil {
			return fmt.Errorf("clearing credentials: %w", err)
		}
		fmt.Fprintln(os.Stdout, "Logged out successfully.")
		return nil
	},
}

var whoamiCmd = &cobra.Command{
	Use:   "whoami",
	Short: "Print current user info from the stored token",
	RunE: func(cmd *cobra.Command, args []string) error {
		cfg, err := config.Load()
		if err != nil {
			return fmt.Errorf("not configured. Run 'heimdall login' first")
		}
		if cfg.Auth.AccessToken == "" {
			return fmt.Errorf("not authenticated. Run 'heimdall login' first")
		}

		claims, err := parseJWTClaims(cfg.Auth.AccessToken)
		if err != nil {
			return fmt.Errorf("parsing token: %w", err)
		}

		email, _ := claims["email"].(string)
		sub, _ := claims["sub"].(string)
		name, _ := claims["name"].(string)

		if email != "" {
			fmt.Printf("Email:   %s\n", email)
		}
		if name != "" {
			fmt.Printf("Name:    %s\n", name)
		}
		if sub != "" {
			fmt.Printf("Subject: %s\n", sub)
		}
		fmt.Printf("Server:  %s\n", cfg.ServerURL)
		if cfg.IsAuthenticated() {
			fmt.Printf("Expires: %s\n", cfg.Auth.ExpiresAt.Local().Format(time.RFC1123))
		} else {
			fmt.Println("Token:   EXPIRED")
		}
		return nil
	},
}

func init() {
	loginCmd.Flags().StringVar(&loginServer, "server", "", "Heimdall server URL (required)")
	loginCmd.Flags().StringVar(&loginIssuer, "issuer", "", "OIDC issuer URL (required)")
	loginCmd.Flags().StringVar(&loginClientID, "client-id", "heimdall-cli", "OAuth client ID")
	loginCmd.Flags().BoolVar(&loginDevice, "device", false, "Use device code flow instead of browser PKCE")

	rootCmd.AddCommand(loginCmd)
	rootCmd.AddCommand(logoutCmd)
	rootCmd.AddCommand(whoamiCmd)
}

// fetchDiscovery retrieves and parses the OIDC discovery document.
func fetchDiscovery(issuer string) (*oidcDiscovery, error) {
	discoveryURL := strings.TrimRight(issuer, "/") + "/.well-known/openid-configuration"
	resp, err := http.Get(discoveryURL) //nolint:gosec
	if err != nil {
		return nil, fmt.Errorf("fetching %s: %w", discoveryURL, err)
	}
	defer resp.Body.Close()

	data, err := io.ReadAll(resp.Body)
	if err != nil {
		return nil, fmt.Errorf("reading discovery response: %w", err)
	}
	if resp.StatusCode != http.StatusOK {
		return nil, fmt.Errorf("discovery endpoint returned %d", resp.StatusCode)
	}

	var disc oidcDiscovery
	if err := json.Unmarshal(data, &disc); err != nil {
		return nil, fmt.Errorf("parsing discovery document: %w", err)
	}
	return &disc, nil
}

// pkceFlow performs the PKCE authorization code flow via a local callback server.
func pkceFlow(disc *oidcDiscovery, clientID string) (*tokenResponse, error) {
	listener, err := net.Listen("tcp", "127.0.0.1:0")
	if err != nil {
		return nil, fmt.Errorf("starting local callback server: %w", err)
	}
	port := listener.Addr().(*net.TCPAddr).Port
	redirectURI := fmt.Sprintf("http://127.0.0.1:%d/callback", port)

	// Generate PKCE code_verifier and code_challenge (S256).
	verifierBytes := make([]byte, 32)
	if _, err := rand.Read(verifierBytes); err != nil {
		return nil, fmt.Errorf("generating code verifier: %w", err)
	}
	codeVerifier := base64.RawURLEncoding.EncodeToString(verifierBytes)
	sum := sha256.Sum256([]byte(codeVerifier))
	codeChallenge := base64.RawURLEncoding.EncodeToString(sum[:])

	// Generate state.
	stateBytes := make([]byte, 16)
	if _, err := rand.Read(stateBytes); err != nil {
		return nil, fmt.Errorf("generating state: %w", err)
	}
	state := base64.RawURLEncoding.EncodeToString(stateBytes)

	authURL, err := url.Parse(disc.AuthorizationEndpoint)
	if err != nil {
		return nil, fmt.Errorf("parsing authorization endpoint: %w", err)
	}
	q := authURL.Query()
	q.Set("response_type", "code")
	q.Set("client_id", clientID)
	q.Set("redirect_uri", redirectURI)
	q.Set("scope", "openid profile email offline_access")
	q.Set("code_challenge", codeChallenge)
	q.Set("code_challenge_method", "S256")
	q.Set("state", state)
	authURL.RawQuery = q.Encode()

	codeCh := make(chan string, 1)
	errCh := make(chan error, 1)

	mux := http.NewServeMux()
	mux.HandleFunc("/callback", func(w http.ResponseWriter, r *http.Request) {
		qp := r.URL.Query()
		if errParam := qp.Get("error"); errParam != "" {
			fmt.Fprintf(w, "Authentication failed: %s", errParam)
			errCh <- fmt.Errorf("auth error: %s — %s", errParam, qp.Get("error_description"))
			return
		}
		if gotState := qp.Get("state"); gotState != state {
			fmt.Fprint(w, "Invalid state. Please try again.")
			errCh <- fmt.Errorf("invalid state parameter in callback")
			return
		}
		code := qp.Get("code")
		if code == "" {
			fmt.Fprint(w, "Missing authorization code.")
			errCh <- fmt.Errorf("missing authorization code in callback")
			return
		}
		fmt.Fprint(w, "<html><body><h2>Authentication successful!</h2><p>You can close this tab.</p></body></html>")
		codeCh <- code
	})

	server := &http.Server{Handler: mux}
	go func() {
		if err := server.Serve(listener); err != nil && err != http.ErrServerClosed {
			// Normal on shutdown — ignore.
		}
	}()
	defer server.Close()

	fmt.Printf("Opening browser for authentication...\n")
	fmt.Printf("If the browser does not open automatically, visit:\n  %s\n\n", authURL.String())
	_ = openBrowser(authURL.String())

	select {
	case code := <-codeCh:
		return exchangeCode(disc.TokenEndpoint, clientID, code, redirectURI, codeVerifier)
	case err := <-errCh:
		return nil, err
	case <-time.After(5 * time.Minute):
		return nil, fmt.Errorf("authentication timed out after 5 minutes")
	}
}

// deviceCodeFlow performs the RFC 8628 device authorization grant flow.
func deviceCodeFlow(disc *oidcDiscovery, clientID string) (*tokenResponse, error) {
	if disc.DeviceAuthorizationEndpoint == "" {
		return nil, fmt.Errorf("OIDC provider does not support device code flow")
	}

	resp, err := http.PostForm(disc.DeviceAuthorizationEndpoint, url.Values{
		"client_id": {clientID},
		"scope":     {"openid profile email offline_access"},
	})
	if err != nil {
		return nil, fmt.Errorf("device authorization request: %w", err)
	}
	defer resp.Body.Close()

	data, err := io.ReadAll(resp.Body)
	if err != nil {
		return nil, fmt.Errorf("reading device authorization response: %w", err)
	}

	var dcResp deviceCodeResponse
	if err := json.Unmarshal(data, &dcResp); err != nil {
		return nil, fmt.Errorf("parsing device authorization response: %w", err)
	}

	fmt.Printf("\nTo authenticate, visit:\n  %s\n\nEnter code: %s\n\n", dcResp.VerificationURI, dcResp.UserCode)

	interval := dcResp.Interval
	if interval <= 0 {
		interval = 5
	}
	deadline := time.Now().Add(time.Duration(dcResp.ExpiresIn) * time.Second)

	for time.Now().Before(deadline) {
		time.Sleep(time.Duration(interval) * time.Second)

		tok, pending, err := pollDeviceToken(disc.TokenEndpoint, clientID, dcResp.DeviceCode)
		if err != nil {
			return nil, err
		}
		if pending {
			continue
		}
		return tok, nil
	}

	return nil, fmt.Errorf("device code flow timed out")
}

func pollDeviceToken(tokenEndpoint, clientID, deviceCode string) (tok *tokenResponse, pending bool, err error) {
	resp, err := http.PostForm(tokenEndpoint, url.Values{
		"grant_type":  {"urn:ietf:params:oauth:grant-type:device_code"},
		"client_id":   {clientID},
		"device_code": {deviceCode},
	})
	if err != nil {
		return nil, false, fmt.Errorf("polling token endpoint: %w", err)
	}
	defer resp.Body.Close()

	data, err := io.ReadAll(resp.Body)
	if err != nil {
		return nil, false, fmt.Errorf("reading token response: %w", err)
	}

	var tokResp tokenResponse
	if err := json.Unmarshal(data, &tokResp); err != nil {
		return nil, false, fmt.Errorf("parsing token response: %w", err)
	}

	switch tokResp.Error {
	case "":
		return &tokResp, false, nil
	case "authorization_pending":
		return nil, true, nil
	case "slow_down":
		time.Sleep(5 * time.Second)
		return nil, true, nil
	default:
		return nil, false, fmt.Errorf("token error: %s — %s", tokResp.Error, tokResp.ErrorDesc)
	}
}

func exchangeCode(tokenEndpoint, clientID, code, redirectURI, codeVerifier string) (*tokenResponse, error) {
	resp, err := http.PostForm(tokenEndpoint, url.Values{
		"grant_type":    {"authorization_code"},
		"client_id":     {clientID},
		"code":          {code},
		"redirect_uri":  {redirectURI},
		"code_verifier": {codeVerifier},
	})
	if err != nil {
		return nil, fmt.Errorf("token exchange request: %w", err)
	}
	defer resp.Body.Close()

	data, err := io.ReadAll(resp.Body)
	if err != nil {
		return nil, fmt.Errorf("reading token response: %w", err)
	}

	var tok tokenResponse
	if err := json.Unmarshal(data, &tok); err != nil {
		return nil, fmt.Errorf("parsing token response: %w", err)
	}
	if tok.Error != "" {
		return nil, fmt.Errorf("token error: %s — %s", tok.Error, tok.ErrorDesc)
	}
	return &tok, nil
}

// openBrowser opens the given URL in the system default browser.
func openBrowser(rawURL string) error {
	switch runtime.GOOS {
	case "darwin":
		return exec.Command("open", rawURL).Start()
	case "windows":
		return exec.Command("cmd", "/c", "start", rawURL).Start()
	default:
		return exec.Command("xdg-open", rawURL).Start()
	}
}

// parseJWTClaims decodes the payload of a JWT and returns its claims.
// It does NOT verify the signature — server-side validation handles that.
func parseJWTClaims(token string) (map[string]interface{}, error) {
	parts := strings.Split(token, ".")
	if len(parts) != 3 {
		return nil, fmt.Errorf("invalid JWT: expected 3 parts, got %d", len(parts))
	}
	payload, err := base64.RawURLEncoding.DecodeString(parts[1])
	if err != nil {
		return nil, fmt.Errorf("decoding JWT payload: %w", err)
	}
	var claims map[string]interface{}
	if err := json.Unmarshal(payload, &claims); err != nil {
		return nil, fmt.Errorf("parsing JWT claims: %w", err)
	}
	return claims, nil
}
