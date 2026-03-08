using System.CommandLine;
using System.CommandLine.IO;

namespace Contractly.Tests.Profile;

/// <summary>
/// A test console that captures output for assertions.
/// Named FakeConsole to avoid conflict with System.CommandLine.IO.TestConsole.
/// </summary>
public class FakeConsole : IConsole
{
    private readonly FakeStreamWriter _out = new();
    private readonly FakeStreamWriter _error = new();

    public IStandardStreamWriter Out => _out;
    public IStandardStreamWriter Error => _error;

    public bool IsOutputRedirected => true;
    public bool IsErrorRedirected => true;
    public bool IsInputRedirected => true;

    public string GetOutput() => _out.ToString();
    public string GetErrorOutput() => _error.ToString();

    private class FakeStreamWriter : IStandardStreamWriter
    {
        private readonly System.Text.StringBuilder _sb = new();

        public void Write(string? value)
        {
            _sb.Append(value);
        }

        public override string ToString() => _sb.ToString();
    }
}
