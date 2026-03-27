package cmd

import (
	"encoding/json"
	"fmt"
	"os"
	"text/tabwriter"

	"github.com/spf13/cobra"
)

// AdminUser represents a user in the admin listing.
type AdminUser struct {
	ID          string `json:"id"`
	Email       string `json:"email"`
	DisplayName string `json:"displayName"`
	CreatedAt   string `json:"createdAt"`
}

// AdminVault represents a vault in the admin listing.
type AdminVault struct {
	ID          string `json:"id"`
	Name        string `json:"name"`
	Description string `json:"description"`
	CreatedAt   string `json:"createdAt"`
	MemberCount int    `json:"memberCount"`
}

var adminCmd = &cobra.Command{
	Use:   "admin",
	Short: "Admin operations (requires admin role)",
}

var adminUsersCmd = &cobra.Command{
	Use:   "users",
	Short: "Manage organisation users",
}

var adminUsersListCmd = &cobra.Command{
	Use:     "ls",
	Aliases: []string{"list"},
	Short:   "List all organisation users",
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		data, err := client.Get("/api/admin/users")
		if err != nil {
			return fmt.Errorf("listing users: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var users []AdminUser
		if err := json.Unmarshal(data, &users); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}

		tw := tabwriter.NewWriter(os.Stdout, 0, 0, 2, ' ', 0)
		fmt.Fprintln(tw, "ID\tEMAIL\tDISPLAY NAME\tCREATED")
		for _, u := range users {
			fmt.Fprintf(tw, "%s\t%s\t%s\t%s\n", u.ID, u.Email, u.DisplayName, u.CreatedAt)
		}
		tw.Flush()
		return nil
	},
}

var adminVaultsCmd = &cobra.Command{
	Use:   "vaults",
	Short: "Manage all organisation vaults",
}

var adminVaultsListCmd = &cobra.Command{
	Use:     "ls",
	Aliases: []string{"list"},
	Short:   "List all organisation vaults (admin view)",
	RunE: func(cmd *cobra.Command, args []string) error {
		_, client, err := loadAuth()
		if err != nil {
			return err
		}

		data, err := client.Get("/api/admin/vaults")
		if err != nil {
			return fmt.Errorf("listing vaults: %w", err)
		}

		if outputFormat == "json" {
			fmt.Println(string(data))
			return nil
		}

		var vaultList []AdminVault
		if err := json.Unmarshal(data, &vaultList); err != nil {
			return fmt.Errorf("parsing response: %w", err)
		}

		tw := tabwriter.NewWriter(os.Stdout, 0, 0, 2, ' ', 0)
		fmt.Fprintln(tw, "ID\tNAME\tDESCRIPTION\tMEMBERS\tCREATED")
		for _, v := range vaultList {
			desc := v.Description
			if desc == "" {
				desc = "—"
			}
			fmt.Fprintf(tw, "%s\t%s\t%s\t%d\t%s\n", v.ID, v.Name, desc, v.MemberCount, v.CreatedAt)
		}
		tw.Flush()
		return nil
	},
}

func init() {
	adminUsersCmd.AddCommand(adminUsersListCmd)
	adminVaultsCmd.AddCommand(adminVaultsListCmd)

	adminCmd.AddCommand(adminUsersCmd)
	adminCmd.AddCommand(adminVaultsCmd)

	rootCmd.AddCommand(adminCmd)
}
