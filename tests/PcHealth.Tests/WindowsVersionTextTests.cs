using PcHealth.Core.Windows;

namespace PcHealth.Tests;

public sealed class WindowsVersionTextTests
{
    [Fact]
    public void Windows_11_is_named_even_though_its_registry_says_windows_10()
    {
        Assert.Equal(
            "Windows 11 Pro, version 25H2 (build 26200.7462)",
            WindowsVersionText.Describe("Windows 10 Pro", "25H2", 26200, 7462));
    }

    [Fact]
    public void Windows_10_keeps_its_name()
    {
        Assert.Equal(
            "Windows 10 Home, version 22H2 (build 19045.5247)",
            WindowsVersionText.Describe("Windows 10 Home", "22H2", 19045, 5247));
    }

    [Fact]
    public void Missing_parts_are_left_out()
    {
        Assert.Equal("Windows (build 26200)", WindowsVersionText.Describe(null, null, 26200, 0));
        Assert.Equal("Windows 11 Pro", WindowsVersionText.Describe("Windows 11 Pro", " ", 0, 0));
    }

    [Fact]
    public void This_pc_reports_a_windows_version()
    {
        string version = new WindowsPcReader().ReadWindowsVersion();
        Assert.StartsWith("Windows", version);
        Assert.Contains("build", version);
    }
}
