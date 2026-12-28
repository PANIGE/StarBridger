using Eto.Drawing;
using Eto.Forms;
using ShellCommand = StarBridger.Contracts.Core.Shell.Command;
using ShellArgument = StarBridger.Contracts.Core.Shell.Argument;
using StarBridger.SDK;
using StarBridger.SDK.Controllers.Shell;
using StarBridger.SDK.Exceptions;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace StarBridger.UI;

public partial class MainForm : Form
{
  private readonly StarBridgerClient _client = new();
  private readonly UITimer _statusTimer = new() { Interval = 2 };

  private readonly Label _statusLight = new() { Text = "●", TextColor = Colors.Gray };
  private readonly Label _statusLabel = new() { Text = "Checking Host..." };

  private readonly Button _startButton = new() { Text = "START", Size = new Size(154, 52), Enabled = false };
  private readonly Button _stopButton = new() { Text = "STOP", Size = new Size(154, 52), Enabled = false };
  private readonly Button _shellButton = new() { Text = "Open Shell", Size = new Size(108, 26) };

  private readonly PasswordBox _authenticationKey = new();
  private readonly Button _saveAuthenticationKeyButton = new() { Text = "Save key", Size = new Size(108, 26), Enabled = false };
  private readonly Label _authenticationKeyStatus = new() { Text = "Enter the game's telemetry passphrase.", TextColor = Colors.Gray };

  private bool _hostRunning;
  private bool _savingAuthenticationKey;
  private bool _checkingStatus;
  private bool _closed;

  public MainForm()
  {
    Title = "StarBridger";
    ClientSize = new Size(350, 250);
    Resizable = false;
    Icon = Icon.FromResource(@"StarBridger.UI.ressources.icon.ico");

    Content = new StackLayout
    {
      Padding = 16,
      Spacing = 10,
      HorizontalContentAlignment = HorizontalAlignment.Stretch,
      Items =
      {
        new StackLayout
        {
          Orientation = Orientation.Horizontal,
          Spacing = 8,
          Items = { _statusLight, _statusLabel }
        },
        new StackLayout
        {
          Orientation = Orientation.Horizontal,
          Spacing = 10,
          Items = { _startButton, _stopButton }
        },
        new StackLayout
        {
          Spacing = 5,
          HorizontalContentAlignment = HorizontalAlignment.Stretch,
          Items =
          {
            new Label { Text = "Authentication key" },
            new StackLayout
            {
              Orientation = Orientation.Horizontal,
              Spacing = 8,
              Items =
              {
                new StackLayoutItem(_authenticationKey, true),
                _saveAuthenticationKeyButton
              }
            },
            _authenticationKeyStatus
          }
        },
        new StackLayout
        {
          Orientation = Orientation.Horizontal,
          Items =
          {
            new StackLayoutItem(new Panel(), true),
            _shellButton
          }
        }
      }
    };

    _startButton.Click += (_, _) => StartHost();
    _stopButton.Click += async (_, _) => await StopHostAsync();
    _shellButton.Click += (_, _) => OpenShell();
    _saveAuthenticationKeyButton.Click += async (_, _) => await SaveAuthenticationKeyAsync();
    _authenticationKey.TextChanged += (_, _) =>
    {
      if (!_savingAuthenticationKey)
      {
        _authenticationKeyStatus.Text = "Enter the game's telemetry passphrase.";
        _authenticationKeyStatus.TextColor = Colors.Gray;
      }

      UpdateAuthenticationControls();
    };

    _statusTimer.Elapsed += async (_, _) => await RefreshStatusAsync();

    Shown += async (_, _) =>
    {
      _statusTimer.Start();
      await RefreshStatusAsync();
    };

    Closed += async (_, _) =>
    {
      _closed = true;
      _statusTimer.Stop();
      _statusTimer.Dispose();
      await _client.DisposeAsync();
    };
  }

  private void StartHost()
  {
    try
    {
      string hostPath = GetExecutablePath("StarBridger.Host.exe");
      EnsureExists(hostPath);

      using Process? process = Process.Start(new ProcessStartInfo
      {
        FileName = hostPath,
        WorkingDirectory = AppContext.BaseDirectory,
        UseShellExecute = false,
        CreateNoWindow = true
      })
        ?? throw new InvalidOperationException("Could not launch the Host process.");

      SetStatus("Starting Host...", Colors.Orange, null);
    }
    catch (Exception ex)
    {
      MessageBox.Show(this, $"Failed to start Host:\n{ex.Message}");
    }
  }

  private async Task StopHostAsync()
  {
    SetStatus("Stopping Host...", Colors.Orange, null);

    try
    {
      // The Shell uses a separate pipe per command; RunAsync() is not required.
      await _client.Shell.ShutdownHostAsync();
    }
    catch (Exception ex)
    {
      MessageBox.Show(this, $"Failed to stop Host:\n{ex.Message}");
    }

    await RefreshStatusAsync();
  }

  private async Task SaveAuthenticationKeyAsync()
  {
    if (_closed || !_hostRunning || _savingAuthenticationKey ||
        string.IsNullOrWhiteSpace(_authenticationKey.Text))
      return;

    _savingAuthenticationKey = true;
    UpdateAuthenticationControls();
    _authenticationKeyStatus.Text = "Saving authentication key...";
    _authenticationKeyStatus.TextColor = Colors.Orange;

    try
    {
      ShellCommand command = new()
      {
        CommandText = "host.setauthenticationkey",
        Arguments = [new ShellArgument("key", _authenticationKey.Text)]
      };

      // Shell commands use their own pipe; no MainBus connection is needed.
      using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
      ShellCommandResult result = await _client.Shell.ExecuteAsync(command, timeout.Token);

      if (_closed)
        return;

      if (result.Success)
      {
        _authenticationKey.Text = string.Empty;
        _authenticationKeyStatus.Text = "Authentication key saved.";
        _authenticationKeyStatus.TextColor = Colors.Green;
      }
      else
      {
        // Do not display arbitrary shell output: it may contain the key.
        _authenticationKeyStatus.Text = "Host rejected the key update.";
        _authenticationKeyStatus.TextColor = Colors.Red;
      }
    }
    catch (Exception)
    {
      if (!_closed)
      {
        _authenticationKeyStatus.Text = "Failed to save key. Check Host status.";
        _authenticationKeyStatus.TextColor = Colors.Red;
      }
    }
    finally
    {
      _savingAuthenticationKey = false;
      if (!_closed)
        UpdateAuthenticationControls();
    }
  }

  private void UpdateAuthenticationControls()
  {
    if (_closed)
      return;

    _authenticationKey.Enabled = !_savingAuthenticationKey;
    _saveAuthenticationKeyButton.Enabled = _hostRunning &&
      !_savingAuthenticationKey && !string.IsNullOrWhiteSpace(_authenticationKey.Text);
    _stopButton.Enabled = _hostRunning && !_savingAuthenticationKey;
  }

  private void OpenShell()
  {
    try
    {
      string shellPath = GetExecutablePath("StarBridger.Shell.exe");
      EnsureExists(shellPath);

      using Process? process = Process.Start(new ProcessStartInfo
      {
        FileName = shellPath,
        WorkingDirectory = AppContext.BaseDirectory,
        UseShellExecute = true
      })
        ?? throw new InvalidOperationException("Could not launch the Shell process.");
    }
    catch (Exception ex)
    {
      MessageBox.Show(this, $"Failed to open Shell:\n{ex.Message}");
    }
  }

  private async Task RefreshStatusAsync()
  {
    if (_checkingStatus || _closed)
      return;

    _checkingStatus = true;

    try
    {
      // A successful Shell response means the Host is reachable.
      await _client.Shell.GetHostStatusAsync();
      SetStatus("Host running", Colors.Green, true);
    }
    catch (TimeoutException)
    {
      SetStatus("Host stopped", Colors.Red, false);
    }
    catch (ShellCommandException)
    {
      SetStatus("Host status unavailable", Colors.Orange, null);
    }
    catch (IOException)
    {
      SetStatus("Host stopped", Colors.Red, false);
    }
    catch (Exception)
    {
      SetStatus("Host status error", Colors.Orange, null);
    }
    finally
    {
      _checkingStatus = false;
    }
  }

  private void SetStatus(string text, Color color, bool? running)
  {
    Application.Instance.AsyncInvoke(() =>
    {
      if (_closed)
        return;

      _statusLight.TextColor = color;
      _statusLabel.Text = text;
      _startButton.Enabled = running == false;
      _hostRunning = running == true;
      UpdateAuthenticationControls();
    });
  }

  private static string GetExecutablePath(string filename)
  {
    return Path.Combine(AppContext.BaseDirectory, filename);
  }

  private static void EnsureExists(string path)
  {
    if (!File.Exists(path))
      throw new FileNotFoundException("Executable not found in the application directory.", path);
  }
}
