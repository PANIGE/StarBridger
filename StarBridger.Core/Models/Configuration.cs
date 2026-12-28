using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace StarBridger.Core.Models;

public class Configuration
{
  [JsonProperty("authenticationKey")]
  public string? AuthenticationKey { get; internal set; }  
}
