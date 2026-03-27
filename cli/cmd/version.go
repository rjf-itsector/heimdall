package cmd

import (
	"fmt"
	"runtime"

	"github.com/spf13/cobra"
)

// Version variables are set at build time via ldflags.
var (
	Version   = "dev"
	GitCommit = "unknown"
	BuildDate = "unknown"
)

var versionCmd = &cobra.Command{
	Use:   "version",
	Short: "Print version and build information",
	Run: func(cmd *cobra.Command, args []string) {
		fmt.Printf("heimdall %s\n", Version)
		fmt.Printf("  Git commit:  %s\n", GitCommit)
		fmt.Printf("  Build date:  %s\n", BuildDate)
		fmt.Printf("  Go version:  %s\n", runtime.Version())
		fmt.Printf("  OS/Arch:     %s/%s\n", runtime.GOOS, runtime.GOARCH)
	},
}

func init() {
	rootCmd.AddCommand(versionCmd)
}
