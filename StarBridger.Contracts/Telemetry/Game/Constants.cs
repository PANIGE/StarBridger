using System;
using System.Collections.Generic;
using System.Text;

namespace StarBridger.Contracts.Telemetry.Game;

public static class Constants
{
  public static Version Version1 { get; } = new Version(1, 0, 0);
  public static Version Version2 { get; } = new Version(2, 0, 0);
  public static Version LatestVersion => Version2;
  public static Version LowestSupportedVersion => Version1;
}
