package cmd

import (
	"bufio"
	"encoding/json"
	"fmt"
	"io"
	"os"
	"strings"
	"text/tabwriter"

	"github.com/spf13/cobra"
)

// Secret represents a secret metadata item returned by the API.
type Secret struct {
	ID        string `json:"id"`
	VaultID   string `json:"vaultId"`
	Name      string `json:"name"`
	Type      int    `json:"type"` // 1=KeyValue, 2=File, 3=Json
	CreatedAt string `json:"createdAt"`
	CreatedBy string `json:"createdBy"`
}

// SecretDetail extends Secret with the encrypted value.
type SecretDetail struct {
	Secret
	EncryptedValue string `json:"encryptedValue"`
	IV             string `json:"iv"`
	Tag            string `json:"tag"`
}

// SecretVersion represents a historical version of a secret.
type SecretVersion struct {
	ID             string `json:"id"`
	VersionNumber  int    `json:"versionNumber"`
	EncryptedValue string `json:"encryptedValue"`
	CreatedAt      string `json:"createdAt"`
	CreatedBy      string `json:"createdBy"`
}

// secretTypeLabel returns a human-readable label for a secret type.
func secretTypeLabel(t int) string {
	switch t {
	case 1:
		return "KV String"
	case 2:
		return "File/Cert"
	case 3:
		return "JSON"

	default:
		return fmt.Sprintf("unknown(%d)", t)
	}
}

// formatSecretTable writes a tabwriter-formatted table of secrets to w.
func formatSecretTable(w io.Writer, secrets []Secret) {
	tw := tabwriter.NewWriter(w, 0, 0, 2, ' ', 0)
	fmt.Fprintln(tw, "ID\tNAME\tTYPE\tCREATED")
	for _, s := range secrets {
		fmt.Fprintf(tw, "%s\t%s\t%s\t%s\n", s.ID, s.Name, secretTypeLabel(s.Type), s.CreatedAt)
	}
	tw.Flush()
}

// promptLine prints a prompt and reads a single line of input.
func promptLine(prompt string) (string, error) {
	fmt.Print(prompt)
	scanner := bufio.NewScanner(os.Stdin)
	if !scanner.Scan() {
		if err := scanner.Err(); err != nil {
			return "", err
		}
		return "", fmt.Errorf("unexpected EOF")
	}
	return strings.TrimSpace(scanner.Text()), nil
}

var secretsCmd = &cobra.Command{
	Use:   "secrets",
	Short: "Manage secrets",
}

var secretsListCmd = &cobra.Command{
	Use:     "ls <vault-id>",
	Aliases: []string{"list"},
	Short:   "List secrets in a vault",
	Args:    cobra.ExactArgs(1),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		data, err := client.Get("/api/vaults/" + vaultID + "/secrets")
		if err != nil {
			return fmt.Errorf("listing secrets: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var secrets []Secret
		if err := json.Unmarshal(data, &secrets); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}
		formatSecretTable(os.Stdout, secrets)
		return nil
	},
}

var secretsGetCmd = &cobra.Command{
	Use:   "get <vault-id> <secret-id>",
	Short: "Get a secret (displays encrypted value — zero-knowledge CLI)",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		secretID := args[1]
		data, err := client.Get("/api/vaults/" + vaultID + "/secrets/" + secretID)
		if err != nil {
			return fmt.Errorf("getting secret: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var s SecretDetail
		if err := json.Unmarshal(data, &s); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}

		fmt.Printf("ID:              %s\n", s.ID)
		fmt.Printf("Name:            %s\n", s.Name)
		fmt.Printf("Type:            %s\n", secretTypeLabel(s.Type))
		fmt.Printf("Created:         %s\n", s.CreatedAt)
		fmt.Printf("Created By:      %s\n", s.CreatedBy)
		fmt.Printf("Encrypted Value: %s\n", s.EncryptedValue)
		fmt.Printf("IV:              %s\n", s.IV)
		fmt.Printf("Tag:             %s\n", s.Tag)
		fmt.Println()
		fmt.Println("Note: The CLI displays the encrypted value only. Decryption requires your private key (browser UI).")
		return nil
	},
}

var secretsCreateCmd = &cobra.Command{
	Use:   "create <vault-id>",
	Short: "Create a new secret (interactive — supply pre-encrypted base64 value)",
	Args:  cobra.ExactArgs(1),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]

		name, err := promptLine("Secret name: ")
		if err != nil {
			return fmt.Errorf("reading name: %w", err)
		}
		if name == "" {
			return fmt.Errorf("name cannot be empty")
		}

		secretType, err := promptLine("Type (kv/file/json) [kv]: ")
		if err != nil {
			return fmt.Errorf("reading type: %w", err)
		}
		if secretType == "" {
			secretType = "kv"
		}

		secretTypeInt := 1
		switch secretType {
		case "kv":
			secretTypeInt = 1
		case "file":
			secretTypeInt = 2
		case "json":
			secretTypeInt = 3
		default:
			return fmt.Errorf("invalid secret type: %s (must be kv, file, or json)", secretType)
		}

		encValue, err := promptLine("Encrypted value (base64): ")
		if err != nil {
			return fmt.Errorf("reading encrypted value: %w", err)
		}

		iv, err := promptLine("IV (base64): ")
		if err != nil {
			return fmt.Errorf("reading IV: %w", err)
		}

		tag, err := promptLine("Tag (base64): ")
		if err != nil {
			return fmt.Errorf("reading tag: %w", err)
		}

		body, err := json.Marshal(map[string]interface{}{
			"name":             name,
			"secretType":       secretTypeInt,
			"ciphertextBase64": encValue,
			"ivBase64":         iv,
			"tagBase64":        tag,
		})
		if err != nil {
			return fmt.Errorf("encoding request: %w", err)
		}

		data, err := client.Post("/api/vaults/"+vaultID+"/secrets", body)
		if err != nil {
			return fmt.Errorf("creating secret: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var s Secret
		if err := json.Unmarshal(data, &s); err != nil {
			fmt.Println("Secret created.")
			return nil
		}
		fmt.Printf("Secret created: %s (%s)\n", s.Name, s.ID)
		return nil
	},
}

var secretsUpdateCmd = &cobra.Command{
	Use:   "update <vault-id> <secret-id>",
	Short: "Update a secret (interactive — supply pre-encrypted base64 value)",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		secretID := args[1]

		encValue, err := promptLine("Encrypted value (base64): ")
		if err != nil {
			return fmt.Errorf("reading encrypted value: %w", err)
		}

		iv, err := promptLine("IV (base64): ")
		if err != nil {
			return fmt.Errorf("reading IV: %w", err)
		}

		tag, err := promptLine("Tag (base64): ")
		if err != nil {
			return fmt.Errorf("reading tag: %w", err)
		}

		body, err := json.Marshal(map[string]interface{}{
			"encryptedValue": encValue,
			"iv":             iv,
			"tag":            tag,
		})
		if err != nil {
			return fmt.Errorf("encoding request: %w", err)
		}

		data, err := client.Put("/api/vaults/"+vaultID+"/secrets/"+secretID, body)
		if err != nil {
			return fmt.Errorf("updating secret: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		fmt.Println("Secret updated.")
		return nil
	},
}

var secretsDeleteCmd = &cobra.Command{
	Use:   "delete <vault-id> <secret-id>",
	Short: "Delete a secret",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		secretID := args[1]

		_, err = client.Delete("/api/vaults/" + vaultID + "/secrets/" + secretID)
		if err != nil {
			return fmt.Errorf("deleting secret: %w", err)
		}

		fmt.Printf("Secret %s deleted.\n", secretID)
		return nil
	},
}

var secretsVersionsCmd = &cobra.Command{
	Use:   "versions <vault-id> <secret-id>",
	Short: "List version history for a secret",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		secretID := args[1]

		data, err := client.Get("/api/vaults/" + vaultID + "/secrets/" + secretID + "/versions")
		if err != nil {
			return fmt.Errorf("listing versions: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var versions []SecretVersion
		if err := json.Unmarshal(data, &versions); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}

		tw := tabwriter.NewWriter(os.Stdout, 0, 0, 2, ' ', 0)
		fmt.Fprintln(tw, "VERSION\tID\tCREATED BY\tCREATED AT")
		for _, v := range versions {
			fmt.Fprintf(tw, "%d\t%s\t%s\t%s\n", v.VersionNumber, v.ID, v.CreatedBy, v.CreatedAt)
		}
		tw.Flush()
		return nil
	},
}

func init() {
	secretsCmd.AddCommand(secretsListCmd)
	secretsCmd.AddCommand(secretsGetCmd)
	secretsCmd.AddCommand(secretsCreateCmd)
	secretsCmd.AddCommand(secretsUpdateCmd)
	secretsCmd.AddCommand(secretsDeleteCmd)
	secretsCmd.AddCommand(secretsVersionsCmd)
	rootCmd.AddCommand(secretsCmd)
}
