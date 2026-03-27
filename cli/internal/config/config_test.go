package config

import (
	"os"
	"path/filepath"
	"testing"
	"time"
)

func TestLoad_ValidFile(t *testing.T) {
	dir := t.TempDir()
	path := filepath.Join(dir, "config.yaml")

	content := `server_url: https://heimdall.example.com
auth:
  access_token: "token123"
  refresh_token: "refresh456"
  expires_at: "2099-01-01T00:00:00Z"
  issuer: "https://keycloak.example.com"`

	if err := os.WriteFile(path, []byte(content), 0600); err != nil {
		t.Fatalf("writing test config: %v", err)
	}

	cfg, err := LoadFrom(path)
	if err != nil {
		t.Fatalf("LoadFrom() error = %v", err)
	}
	if cfg.ServerURL != "https://heimdall.example.com" {
		t.Errorf("ServerURL = %q, want %q", cfg.ServerURL, "https://heimdall.example.com")
	}
	if cfg.Auth.AccessToken != "token123" {
		t.Errorf("Auth.AccessToken = %q, want %q", cfg.Auth.AccessToken, "token123")
	}
	if cfg.Auth.RefreshToken != "refresh456" {
		t.Errorf("Auth.RefreshToken = %q, want %q", cfg.Auth.RefreshToken, "refresh456")
	}
	if cfg.Auth.Issuer != "https://keycloak.example.com" {
		t.Errorf("Auth.Issuer = %q, want %q", cfg.Auth.Issuer, "https://keycloak.example.com")
	}
}

func TestLoad_FileNotFound(t *testing.T) {
	_, err := LoadFrom("/nonexistent/path/to/config.yaml")
	if err == nil {
		t.Error("LoadFrom() expected error for missing file, got nil")
	}
}

func TestLoad_InvalidYAML(t *testing.T) {
	dir := t.TempDir()
	path := filepath.Join(dir, "config.yaml")

	// An unclosed flow sequence is a genuine YAML parse error.
	if err := os.WriteFile(path, []byte("server_url: [\n"), 0600); err != nil {
		t.Fatalf("writing test config: %v", err)
	}

	_, err := LoadFrom(path)
	if err == nil {
		t.Error("LoadFrom() expected error for invalid YAML, got nil")
	}
}

func TestIsAuthenticated(t *testing.T) {
	tests := []struct {
		name string
		cfg  Config
		want bool
	}{
		{
			name: "valid token not expired",
			cfg: Config{
				Auth: AuthConfig{
					AccessToken: "valid.token.here",
					ExpiresAt:   time.Now().Add(1 * time.Hour),
				},
			},
			want: true,
		},
		{
			name: "expired token",
			cfg: Config{
				Auth: AuthConfig{
					AccessToken: "expired.token",
					ExpiresAt:   time.Now().Add(-1 * time.Hour),
				},
			},
			want: false,
		},
		{
			name: "empty access token",
			cfg: Config{
				Auth: AuthConfig{
					AccessToken: "",
					ExpiresAt:   time.Now().Add(1 * time.Hour),
				},
			},
			want: false,
		},
		{
			name: "zero expires_at time",
			cfg: Config{
				Auth: AuthConfig{
					AccessToken: "some.token",
					ExpiresAt:   time.Time{},
				},
			},
			want: false,
		},
		{
			name: "expires exactly now is false",
			cfg: Config{
				Auth: AuthConfig{
					AccessToken: "token",
					ExpiresAt:   time.Now().Add(-1 * time.Millisecond),
				},
			},
			want: false,
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			got := tt.cfg.IsAuthenticated()
			if got != tt.want {
				t.Errorf("IsAuthenticated() = %v, want %v", got, tt.want)
			}
		})
	}
}

func TestSaveTo_RoundTrip(t *testing.T) {
	dir := t.TempDir()
	path := filepath.Join(dir, "subdir", "config.yaml")

	cfg := &Config{
		ServerURL: "https://test.example.com",
		Auth: AuthConfig{
			AccessToken:  "my-access-token",
			RefreshToken: "my-refresh-token",
			ExpiresAt:    time.Date(2099, 1, 1, 0, 0, 0, 0, time.UTC),
			Issuer:       "https://issuer.example.com",
		},
	}

	if err := cfg.SaveTo(path); err != nil {
		t.Fatalf("SaveTo() error = %v", err)
	}

	info, err := os.Stat(path)
	if err != nil {
		t.Fatalf("Stat() error = %v", err)
	}
	if info.Mode().Perm() != 0600 {
		t.Errorf("file permissions = %o, want 0600", info.Mode().Perm())
	}

	loaded, err := LoadFrom(path)
	if err != nil {
		t.Fatalf("LoadFrom() after save error = %v", err)
	}
	if loaded.ServerURL != cfg.ServerURL {
		t.Errorf("ServerURL = %q, want %q", loaded.ServerURL, cfg.ServerURL)
	}
	if loaded.Auth.AccessToken != cfg.Auth.AccessToken {
		t.Errorf("Auth.AccessToken = %q, want %q", loaded.Auth.AccessToken, cfg.Auth.AccessToken)
	}
	if loaded.Auth.RefreshToken != cfg.Auth.RefreshToken {
		t.Errorf("Auth.RefreshToken = %q, want %q", loaded.Auth.RefreshToken, cfg.Auth.RefreshToken)
	}
	if !loaded.Auth.ExpiresAt.Equal(cfg.Auth.ExpiresAt) {
		t.Errorf("Auth.ExpiresAt = %v, want %v", loaded.Auth.ExpiresAt, cfg.Auth.ExpiresAt)
	}
}
