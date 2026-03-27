package cmd

import (
	"encoding/json"
	"fmt"
	"os"
	"text/tabwriter"

	"github.com/spf13/cobra"
)

// ServiceAccount represents a service account returned by the API.
type ServiceAccount struct {
	ID        string `json:"id"`
	Name      string `json:"name"`
	Type      string `json:"type"` // keypair, statickey
	Role      string `json:"role"`
	IsActive  bool   `json:"isActive"`
	CreatedAt string `json:"createdAt"`
}

// ServiceAccountCreated extends ServiceAccount with a one-time API key.
type ServiceAccountCreated struct {
	ServiceAccount
	ApiKey string `json:"apiKey"`
}

var saCmd = &cobra.Command{
	Use:     "sa",
	Short:   "Manage service accounts",
	Aliases: []string{"service-accounts"},
}

var saListCmd = &cobra.Command{
	Use:     "ls <vault-id>",
	Aliases: []string{"list"},
	Short:   "List service accounts for a vault",
	Args:    cobra.ExactArgs(1),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		data, err := client.Get("/api/vaults/" + vaultID + "/service-accounts")
		if err != nil {
			return fmt.Errorf("listing service accounts: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var accounts []ServiceAccount
		if err := json.Unmarshal(data, &accounts); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}

		tw := tabwriter.NewWriter(os.Stdout, 0, 0, 2, ' ', 0)
		fmt.Fprintln(tw, "ID\tNAME\tTYPE\tROLE\tACTIVE\tCREATED")
		for _, a := range accounts {
			active := "yes"
			if !a.IsActive {
				active = "no"
			}
			fmt.Fprintf(tw, "%s\t%s\t%s\t%s\t%s\t%s\n", a.ID, a.Name, a.Type, a.Role, active, a.CreatedAt)
		}
		tw.Flush()
		return nil
	},
}

var saCreateCmd = &cobra.Command{
	Use:   "create <vault-id> <name>",
	Short: "Create a service account for a vault",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		name := args[1]
		saType, _ := cmd.Flags().GetString("type")

		body, err := json.Marshal(map[string]interface{}{
			"name": name,
			"type": saType,
		})
		if err != nil {
			return fmt.Errorf("encoding request: %w", err)
		}

		data, err := client.Post("/api/vaults/"+vaultID+"/service-accounts", body)
		if err != nil {
			return fmt.Errorf("creating service account: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var created ServiceAccountCreated
		if err := json.Unmarshal(data, &created); err != nil {
			fmt.Println("Service account created.")
			return nil
		}

		fmt.Printf("Service account created: %s (%s)\n", created.Name, created.ID)
		if created.ApiKey != "" {
			fmt.Printf("\nAPI Key (shown once — save it now):\n  %s\n\n", created.ApiKey)
			fmt.Println("WARNING: This API key will not be shown again.")
		}
		return nil
	},
}

var saRevokeCmd = &cobra.Command{
	Use:   "revoke <vault-id> <sa-id>",
	Short: "Revoke (delete) a service account",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		saID := args[1]

		_, err = client.Delete("/api/vaults/" + vaultID + "/service-accounts/" + saID)
		if err != nil {
			return fmt.Errorf("revoking service account: %w", err)
		}

		fmt.Printf("Service account %s revoked.\n", saID)
		return nil
	},
}

func init() {
	saCreateCmd.Flags().String("type", "statickey", "Service account type: keypair|statickey")

	saCmd.AddCommand(saListCmd)
	saCmd.AddCommand(saCreateCmd)
	saCmd.AddCommand(saRevokeCmd)

	rootCmd.AddCommand(saCmd)
}
