package cmd

import (
	"encoding/json"
	"fmt"
	"io"
	"os"
	"text/tabwriter"

	"github.com/heimdall/cli/internal/api"
	"github.com/heimdall/cli/internal/config"
	"github.com/spf13/cobra"
)

// Vault represents a vault returned by the API.
type Vault struct {
	ID          string `json:"id"`
	Name        string `json:"name"`
	Description string `json:"description"`
	CreatedAt   string `json:"createdAt"`
	Role        string `json:"role"`
}

// VaultDetail extends Vault with member information.
type VaultDetail struct {
	Vault
	Members []VaultMember `json:"members"`
}

// VaultMember represents a vault member.
type VaultMember struct {
	UserID      string `json:"userId"`
	Email       string `json:"email"`
	DisplayName string `json:"displayName"`
	Role        string `json:"role"`
	AddedAt     string `json:"addedAt"`
}

// formatVaultTable writes a tabwriter-formatted table of vaults to w.
func formatVaultTable(w io.Writer, vaults []Vault) {
	tw := tabwriter.NewWriter(w, 0, 0, 2, ' ', 0)
	fmt.Fprintln(tw, "ID\tNAME\tDESCRIPTION\tROLE\tCREATED")
	for _, v := range vaults {
		desc := v.Description
		if desc == "" {
			desc = "—"
		}
		role := v.Role
		if role == "" {
			role = "—"
		}
		fmt.Fprintf(tw, "%s\t%s\t%s\t%s\t%s\n", v.ID, v.Name, desc, role, v.CreatedAt)
	}
	tw.Flush()
}

// formatMemberTable writes a tabwriter-formatted table of vault members to w.
func formatMemberTable(w io.Writer, members []VaultMember) {
	tw := tabwriter.NewWriter(w, 0, 0, 2, ' ', 0)
	fmt.Fprintln(tw, "USER ID\tEMAIL\tDISPLAY NAME\tROLE\tADDED AT")
	for _, m := range members {
		fmt.Fprintf(tw, "%s\t%s\t%s\t%s\t%s\n", m.UserID, m.Email, m.DisplayName, m.Role, m.AddedAt)
	}
	tw.Flush()
}

// loadAuth loads config and creates an API client, returning an error if unauthenticated.
func loadAuth() (*config.Config, *api.Client, error) {
	cfg, err := config.Load()
	if err != nil {
		return nil, nil, fmt.Errorf("not configured — run 'heimdall login' first")
	}
	if !cfg.IsAuthenticated() {
		return nil, nil, fmt.Errorf("not authenticated — run 'heimdall login' first")
	}
	return cfg, api.New(cfg), nil
}

var vaultsCmd = &cobra.Command{
	Use:   "vaults",
	Short: "Manage vaults",
}

var vaultsListCmd = &cobra.Command{
	Use:     "ls",
	Aliases: []string{"list"},
	Short:   "List vaults you have access to",
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		data, err := client.Get("/api/vaults")
		if err != nil {
			return fmt.Errorf("listing vaults: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var vaults []Vault
		if err := json.Unmarshal(data, &vaults); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}
		formatVaultTable(os.Stdout, vaults)
		return nil
	},
}

var vaultsGetCmd = &cobra.Command{
	Use:   "get <id>",
	Short: "Show vault details and members",
	Args:  cobra.ExactArgs(1),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		data, err := client.Get("/api/vaults/" + vaultID)
		if err != nil {
			return fmt.Errorf("getting vault: %w", err)
		}

		membersData, membersErr := client.Get("/api/vaults/" + vaultID + "/members")

		if outputFormat == "json" {
			fmt.Println(string(data))
			if membersErr == nil {
				fmt.Println(string(membersData))
			}
			return nil
		}

		var v Vault
		if err := json.Unmarshal(data, &v); err != nil {
			return fmt.Errorf("parsing vault response: %w", err)
		}

		fmt.Printf("ID:          %s\n", v.ID)
		fmt.Printf("Name:        %s\n", v.Name)
		fmt.Printf("Description: %s\n", v.Description)
		fmt.Printf("Role:        %s\n", v.Role)
		fmt.Printf("Created:     %s\n", v.CreatedAt)

		if membersErr == nil {
			var members []VaultMember
			if err := json.Unmarshal(membersData, &members); err == nil {
				fmt.Println()
				fmt.Println("Members:")
				formatMemberTable(os.Stdout, members)
			}
		}
		return nil
	},
}

var vaultsCreateCmd = &cobra.Command{
	Use:   "create <name>",
	Short: "Create a new vault",
	Args:  cobra.ExactArgs(1),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		name := args[0]
		desc, _ := cmd.Flags().GetString("description")

		// The CLI uses placeholder WVEK values.
		// Real cryptographic setup is performed by the browser UI.
		body, err := json.Marshal(map[string]interface{}{
			"name":                name,
			"description":         desc,
			"wrappedVekForServer": "",
			"membersWvek":         []interface{}{},
		})
		if err != nil {
			return fmt.Errorf("encoding request: %w", err)
		}

		data, err := client.Post("/api/vaults", body)
		if err != nil {
			return fmt.Errorf("creating vault: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var v Vault
		if err := json.Unmarshal(data, &v); err != nil {
			fmt.Printf("Vault created (ID: unknown)\n")
			return nil
		}
		fmt.Printf("Vault created: %s (%s)\n", v.Name, v.ID)
		return nil
	},
}

// vaultsMembersCmd groups member sub-commands.
var vaultsMembersCmd = &cobra.Command{
	Use:   "members",
	Short: "Manage vault members",
}

var vaultsMembersListCmd = &cobra.Command{
	Use:     "ls <vault-id>",
	Aliases: []string{"list"},
	Short:   "List members of a vault",
	Args:    cobra.ExactArgs(1),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		data, err := client.Get("/api/vaults/" + vaultID + "/members")
		if err != nil {
			return fmt.Errorf("listing members: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var members []VaultMember
		if err := json.Unmarshal(data, &members); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}
		formatMemberTable(os.Stdout, members)
		return nil
	},
}

var vaultsMembersInviteCmd = &cobra.Command{
	Use:   "invite <vault-id> <user-id>",
	Short: "Invite a user to a vault",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		userID := args[1]
		role, _ := cmd.Flags().GetString("role")

		// Wrapped VEK must be provided by the browser UI (crypto flow).
		// The CLI sends the invite with an empty wrappedVek placeholder.
		body, err := json.Marshal(map[string]interface{}{
			"userId":     userID,
			"role":       role,
			"wrappedVek": "",
		})
		if err != nil {
			return fmt.Errorf("encoding request: %w", err)
		}

		_, err = client.Post("/api/vaults/"+vaultID+"/members", body)
		if err != nil {
			return fmt.Errorf("inviting member: %w", err)
		}

		fmt.Printf("User %s invited to vault %s with role %s.\n", userID, vaultID, role)
		return nil
	},
}

var vaultsMembersRemoveCmd = &cobra.Command{
	Use:   "remove <vault-id> <user-id>",
	Short: "Remove a member from a vault",
	Args:  cobra.ExactArgs(2),
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		vaultID := args[0]
		userID := args[1]

		_, err = client.Delete("/api/vaults/" + vaultID + "/members/" + userID)
		if err != nil {
			return fmt.Errorf("removing member: %w", err)
		}

		fmt.Printf("User %s removed from vault %s.\n", userID, vaultID)
		return nil
	},
}

func init() {
	vaultsCreateCmd.Flags().String("description", "", "Vault description")
	vaultsMembersInviteCmd.Flags().String("role", "Reader", "Member role: Owner|Manager|Reader")

	vaultsMembersCmd.AddCommand(vaultsMembersListCmd)
	vaultsMembersCmd.AddCommand(vaultsMembersInviteCmd)
	vaultsMembersCmd.AddCommand(vaultsMembersRemoveCmd)

	vaultsCmd.AddCommand(vaultsListCmd)
	vaultsCmd.AddCommand(vaultsGetCmd)
	vaultsCmd.AddCommand(vaultsCreateCmd)
	vaultsCmd.AddCommand(vaultsMembersCmd)

	rootCmd.AddCommand(vaultsCmd)
}
