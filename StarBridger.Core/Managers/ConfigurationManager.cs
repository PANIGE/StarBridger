using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using StarBridger.Contracts.Core.IO;
using StarBridger.Core.Models;
using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace StarBridger.Core.Managers;

public class ConfigurationManager : BackgroundService
{
  private const string FILENAME = "config.json";
  public Configuration CurrentConfiguration { get; private set; } = new Configuration();

  [SupportedOSPlatform("windows")]
  private const DataProtectionScope SCOPE = DataProtectionScope.CurrentUser;

  [SupportedOSPlatform("windows")]
  private Configuration LoadProtectedConfigWindows()
  {
    Directory.CreateDirectory(Folders.DataDirectory);
    string filePath = Path.Combine(Folders.DataDirectory, FILENAME);

    if (!File.Exists(filePath))
    {
      return new Configuration();
    }

    byte[] encryptedBytes = File.ReadAllBytes(filePath);

    byte[] decryptedBytes = ProtectedData.Unprotect(encryptedData: encryptedBytes, optionalEntropy: null, scope: SCOPE);

    // 4. Convert decrypted bytes back to a UTF-8 JSON string
    string json = Encoding.UTF8.GetString(decryptedBytes);

    // 5. Deserialize into your Models.Configuration class
    return JsonConvert.DeserializeObject<Configuration>(json) ?? new Configuration();
  }

  [SupportedOSPlatform("windows")]
  private static void SaveProtectedConfigWindows(Configuration config)
  {
    ArgumentNullException.ThrowIfNull(config);

    string json = JsonConvert.SerializeObject(config, Formatting.Indented);

    byte[] plainBytes = Encoding.UTF8.GetBytes(json);

    byte[] encryptedBytes = ProtectedData.Protect(userData: plainBytes, optionalEntropy: null, scope: SCOPE
    );

    Directory.CreateDirectory(Folders.DataDirectory);
    string filePath = Path.Combine(Folders.DataDirectory, FILENAME);
    File.WriteAllBytes(filePath, encryptedBytes);
  }

  public void UpdateAuthenticationKey(string newKey)
  {
    ArgumentNullException.ThrowIfNull(newKey);
    CurrentConfiguration.AuthenticationKey = newKey;
    if (OperatingSystem.IsWindows())
    {
      SaveProtectedConfigWindows(CurrentConfiguration);
    }
    else
    {
      throw new PlatformNotSupportedException("ConfigurationManager is only supported on Windows.");
    }
  }

  protected override Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (OperatingSystem.IsWindows())
    {
      CurrentConfiguration = LoadProtectedConfigWindows();
    }
    else
    {
      throw new PlatformNotSupportedException("ConfigurationManager is only supported on Windows.");
    }

    return Task.CompletedTask;
  }
}
