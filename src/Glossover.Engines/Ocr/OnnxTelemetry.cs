using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;

namespace Glossover.Engines.Ocr;

/// <summary>ONNX Runtime tells Microsoft how it is used, unless a program turns that off.</summary>
internal static partial class OnnxTelemetry
{
    private const string Switch = "ORT_DISABLE_TELEMETRY";

    /// <summary>Has to be called before anything else in ONNX Runtime, because it reports its start too.</summary>
    public static void TurnOff()
    {
        // On other systems .NET changes only its own copy of the variables
        if (OperatingSystem.IsWindows()) Environment.SetEnvironmentVariable(Switch, "1");
        else _ = SetVariable(Switch, "1", overwrite: 1);

        // For the events of Windows, which do not depend on the variable
        OrtEnv.Instance().DisableTelemetryEvents();
    }

    [LibraryImport("libc", EntryPoint = "setenv", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int SetVariable(string name, string value, int overwrite);
}
