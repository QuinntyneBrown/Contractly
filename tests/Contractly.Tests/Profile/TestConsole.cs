using System.CommandLine;
using System.CommandLine.IO;

namespace Contractly.Tests.Profile;

/// <summary>
/// A test console that captures output for assertions.
/// </summary>
public class TestConsole : IConsole
{
    private readonly TestStreamWriter _out = new();
    private readonly TestStreamWriter _error = new();

    public IStandardStreamWriter Out => _out;
    public IStandardStreamWriter Error => _error;

    // IConsole requires IsOutputRedirected/IsErrorRedirected/IsInputRedirected in some versions
    public bool IsOutputRedirected => true;
    public bool IsErrorRedirected => true;
    public bool IsInputRedirected => true;

    public string GetOutput() => _out.ToString();
    public string GetErrorOutput() => _error.ToString();

    private class TestStreamWriter : IStandardStreamWriter
    {
        private readonly System.Text.StringBuilder _sb = new();

        public void Write(string? value)
        {
            _sb.Append(value);
        }

        public override string ToString() => _sb.ToString();
    }
}
