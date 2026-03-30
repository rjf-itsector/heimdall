package cmd

import (
	"bytes"
	"strings"
	"testing"
)

func TestSecretTypeLabel(t *testing.T) {
	tests := []struct {
		rawType int
		want    string
	}{
		{1, "KV String"},
		{2, "File/Cert"},
		{3, "JSON"},
		{0, "unknown(0)"},
		{99, "unknown(99)"},
	}

	for _, tt := range tests {
		t.Run(tt.want, func(t *testing.T) {
			got := secretTypeLabel(tt.rawType)
			if got != tt.want {
				t.Errorf("secretTypeLabel(%d) = %q, want %q", tt.rawType, got, tt.want)
			}
		})
	}
}

func TestFormatSecretTable(t *testing.T) {
	tests := []struct {
		name    string
		secrets []Secret
		checkFn func(t *testing.T, output string)
	}{
		{
			name:    "empty list shows header only",
			secrets: []Secret{},
			checkFn: func(t *testing.T, output string) {
				for _, col := range []string{"ID", "NAME", "TYPE", "CREATED"} {
					if !strings.Contains(output, col) {
						t.Errorf("expected header to contain %q", col)
					}
				}
				lines := strings.Split(strings.TrimSpace(output), "\n")
				if len(lines) != 1 {
					t.Errorf("expected 1 line (header only), got %d", len(lines))
				}
			},
		},
		{
			name: "KV secret shows human-readable type label",
			secrets: []Secret{
				{ID: "s1", Name: "db-password", Type: 1, CreatedAt: "2024-06-01"},
			},
			checkFn: func(t *testing.T, output string) {
				if !strings.Contains(output, "KV String") {
					t.Errorf("expected 'KV String' label in output, got:\n%s", output)
				}
				if !strings.Contains(output, "db-password") {
					t.Errorf("expected secret name in output, got:\n%s", output)
				}
			},
		},
		{
			name: "file secret shows File/Cert label",
			secrets: []Secret{
				{ID: "s2", Name: "tls-cert", Type: 2, CreatedAt: "2024-06-02"},
			},
			checkFn: func(t *testing.T, output string) {
				if !strings.Contains(output, "File/Cert") {
					t.Errorf("expected 'File/Cert' label in output, got:\n%s", output)
				}
			},
		},
		{
			name: "json secret shows JSON label",
			secrets: []Secret{
				{ID: "s4", Name: "config", Type: 3, CreatedAt: "2024-06-04"},
			},
			checkFn: func(t *testing.T, output string) {
				if !strings.Contains(output, "JSON") {
					t.Errorf("expected 'JSON' label in output, got:\n%s", output)
				}
			},
		},
		{
			name: "multiple secrets produce correct line count",
			secrets: []Secret{
				{ID: "a", Name: "s1", Type: 1},
				{ID: "b", Name: "s2", Type: 2},
			},
			checkFn: func(t *testing.T, output string) {
				lines := strings.Split(strings.TrimSpace(output), "\n")
				if len(lines) != 3 { // header + 2 rows
					t.Errorf("expected 3 lines, got %d:\n%s", len(lines), output)
				}
			},
		},
	}

	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			var buf bytes.Buffer
			formatSecretTable(&buf, tt.secrets)
			tt.checkFn(t, buf.String())
		})
	}
}
