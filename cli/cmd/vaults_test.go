package cmd

import (
	"bytes"
	"strings"
	"testing"
)

func TestFormatVaultTable(t *testing.T) {
	tests := []struct {
		name    string
		vaults  []Vault
		checkFn func(t *testing.T, output string)
	}{
		{
			name:   "empty list shows header only",
			vaults: []Vault{},
			checkFn: func(t *testing.T, output string) {
				if !strings.Contains(output, "NAME") {
					t.Error("expected header to contain NAME")
				}
				if !strings.Contains(output, "ID") {
					t.Error("expected header to contain ID")
				}
				lines := strings.Split(strings.TrimSpace(output), "\n")
				if len(lines) != 1 {
					t.Errorf("expected 1 line (header only), got %d: %q", len(lines), output)
				}
			},
		},
		{
			name: "single vault row contains all fields",
			vaults: []Vault{
				{
					ID:          "vault-abc-123",
					Name:        "production-secrets",
					Description: "Prod secrets vault",
					Role:        "Owner",
					CreatedAt:   "2024-01-15",
				},
			},
			checkFn: func(t *testing.T, output string) {
				for _, want := range []string{"vault-abc-123", "production-secrets", "Prod secrets vault", "Owner", "2024-01-15"} {
					if !strings.Contains(output, want) {
						t.Errorf("expected output to contain %q, got:\n%s", want, output)
					}
				}
			},
		},
		{
			name: "multiple vaults produce correct line count",
			vaults: []Vault{
				{ID: "id1", Name: "vault1"},
				{ID: "id2", Name: "vault2"},
				{ID: "id3", Name: "vault3"},
			},
			checkFn: func(t *testing.T, output string) {
				lines := strings.Split(strings.TrimSpace(output), "\n")
				// header + 3 data rows = 4 lines
				if len(lines) != 4 {
					t.Errorf("expected 4 lines (1 header + 3 rows), got %d:\n%s", len(lines), output)
				}
			},
		},
		{
			name: "empty description replaced with dash",
			vaults: []Vault{
				{ID: "x", Name: "no-desc", Description: ""},
			},
			checkFn: func(t *testing.T, output string) {
				if !strings.Contains(output, "—") {
					t.Errorf("expected empty description to be shown as '—', got:\n%s", output)
				}
			},
		},
		{
			name: "empty role replaced with dash",
			vaults: []Vault{
				{ID: "x", Name: "no-role", Role: ""},
			},
			checkFn: func(t *testing.T, output string) {
				if !strings.Contains(output, "—") {
					t.Errorf("expected empty role to be shown as '—', got:\n%s", output)
				}
			},
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			var buf bytes.Buffer
			formatVaultTable(&buf, tt.vaults)
			tt.checkFn(t, buf.String())
		})
	}
}

func TestFormatMemberTable(t *testing.T) {
	tests := []struct {
		name    string
		members []VaultMember
		wantCol []string
	}{
		{
			name:    "header row always present",
			members: []VaultMember{},
			wantCol: []string{"USER ID", "EMAIL", "ROLE"},
		},
		{
			name: "member fields appear",
			members: []VaultMember{
				{
					UserID:      "user-001",
					Email:       "alice@example.com",
					DisplayName: "Alice",
					Role:        "Manager",
					AddedAt:     "2024-03-01",
				},
			},
			wantCol: []string{"user-001", "alice@example.com", "Alice", "Manager"},
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			var buf bytes.Buffer
			formatMemberTable(&buf, tt.members)
			output := buf.String()
			for _, want := range tt.wantCol {
				if !strings.Contains(output, want) {
					t.Errorf("expected output to contain %q, got:\n%s", want, output)
				}
			}
		})
	}
}
