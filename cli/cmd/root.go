package cmd

import (
	"fmt"
	"os"
	"path/filepath"

	"github.com/spf13/cobra"
	"github.com/spf13/viper"
)

var cfgFile string
var outputFormat string

var rootCmd = &cobra.Command{
	Use:   "heimdall",
	Short: "Distributed secrets manager CLI",
	Long:  `Heimdall CLI — interact with your Heimdall distributed secrets manager.`,
}

// Execute runs the root command.
func Execute() {
	if err := rootCmd.Execute(); err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
}

func init() {
	cobra.OnInitialize(initConfig)

	rootCmd.PersistentFlags().StringVar(&cfgFile, "config", "", "path to config file (default: $XDG_CONFIG_HOME/heimdall/config.yaml)")
	rootCmd.PersistentFlags().StringVarP(&outputFormat, "output", "o", "table", "output format: json|table")

	_ = viper.BindPFlag("output", rootCmd.PersistentFlags().Lookup("output"))

	// Shell completion command is registered automatically by cobra.
	// Users can run: heimdall completion bash|zsh|fish|powershell
}

func initConfig() {
	if cfgFile != "" {
		viper.SetConfigFile(cfgFile)
	} else {
		configDir := os.Getenv("XDG_CONFIG_HOME")
		if configDir == "" {
			home, err := os.UserHomeDir()
			if err != nil {
				fmt.Fprintln(os.Stderr, "error resolving home directory:", err)
				os.Exit(1)
			}
			configDir = filepath.Join(home, ".config")
		}
		viper.AddConfigPath(filepath.Join(configDir, "heimdall"))
		viper.SetConfigName("config")
		viper.SetConfigType("yaml")
	}

	viper.AutomaticEnv()

	if err := viper.ReadInConfig(); err == nil {
		fmt.Fprintln(os.Stderr, "Using config file:", viper.ConfigFileUsed())
	}
}
