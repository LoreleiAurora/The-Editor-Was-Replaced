using System;
using System.IO;
using System.Reflection;
using TheEditorWasReplaced.Core;

namespace TheEditorWasReplaced.Shared;

internal static class EmbeddedResources
{
  public static byte[] ReadBytes(string resourceName)
  {
    var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
    if (stream == null)
    {
      Plugin.Logger.LogWarning($"Embedded resource '{resourceName}' not found.");
      return Array.Empty<byte>();
    }
    using (stream)
    using (var memory = new MemoryStream())
    {
      stream.CopyTo(memory);
      return memory.ToArray();
    }
  }

  public static string ReadText(string resourceName)
  {
    var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
    if (stream == null)
    {
      Plugin.Logger.LogWarning($"Embedded resource '{resourceName}' not found.");
      return "";
    }
    using (stream)
    using (var reader = new StreamReader(stream))
      return reader.ReadToEnd();
  }
}
