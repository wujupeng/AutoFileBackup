using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AutoFileSystem.Shared;

namespace AutoFileBackup
{
    public partial class TerminalWindow : Window
    {
        public TerminalWindow()
        {
            InitializeComponent();
            TxtOutput.Text = "AutoFileBackup Terminal Simulator v1.0\nType 'help' for available commands.\n";
            TxtInput.Focus();
        }

        private async void BtnSend_Click(object sender, RoutedEventArgs e)
        {
            await ProcessCommand();
        }

        private async void TxtInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await ProcessCommand();
            }
        }

        private async Task ProcessCommand()
        {
            string cmd = TxtInput.Text.Trim();
            if (string.IsNullOrEmpty(cmd)) return;

            AppendLog($"> {cmd}");
            TxtInput.Text = "";

            try
            {
                // Local execution simulation
                // For "help", we can handle it locally or let TerminalService handle it if it supports it.
                // TerminalService expects "command args".

                var result = await TerminalService.ExecuteCommandAsync(cmd);

                if (result.Success)
                {
                    if (result.Data != null)
                    {
                        // Format JSON data if possible
                        string output = System.Text.Json.JsonSerializer.Serialize(result.Data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                        AppendLog(output);
                    }
                    else
                    {
                        AppendLog(result.Output);
                    }
                }
                else
                {
                    AppendLog($"Error: {result.Error}");
                    if (!string.IsNullOrEmpty(result.Output))
                        AppendLog(result.Output);
                }
            }
            catch (Exception ex)
            {
                AppendLog($"Exception: {ex.Message}");
            }
        }

        private void AppendLog(string text)
        {
            TxtOutput.AppendText(text + "\n");
            TxtOutput.ScrollToEnd();
        }
    }
}
