using System.Management;
using PcHealth.Core.Windows;

namespace PcHealth.Tests;

public sealed class PhysicalDiskReaderTests
{
    [Theory]
    [InlineData(ManagementStatus.InvalidClass)]
    [InlineData(ManagementStatus.InvalidNamespace)]
    public void A_missing_storage_class_means_this_windows_does_not_report_disk_health(ManagementStatus code)
    {
        Assert.Equal("This version of Windows doesn't report disk health.", PhysicalDiskReader.ReasonFor(code));
    }

    [Fact]
    public void Refused_access_is_named()
    {
        Assert.Equal(
            "Windows refused access to the disk health information.",
            PhysicalDiskReader.ReasonFor(ManagementStatus.AccessDenied));
    }

    [Fact]
    public void A_slow_answer_is_not_blamed_on_the_windows_version()
    {
        string reason = PhysicalDiskReader.ReasonFor(ManagementStatus.Timedout);
        Assert.StartsWith("Windows took too long", reason);
        Assert.DoesNotContain("version", reason);
    }

    [Theory]
    [InlineData(ManagementStatus.Failed)]
    [InlineData(ManagementStatus.ProviderLoadFailure)]
    [InlineData(ManagementStatus.OutOfMemory)]
    public void Any_other_failure_gets_a_general_reason_with_the_name_of_its_code(ManagementStatus code)
    {
        string reason = PhysicalDiskReader.ReasonFor(code);
        Assert.Equal($"Windows couldn't report disk health this time (WMI error {code}). Run the check again.", reason);
        Assert.DoesNotContain("version", reason);
    }
}
