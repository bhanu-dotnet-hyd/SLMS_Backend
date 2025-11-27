namespace Shared
{
    public record SoftwareInstalledEvent(System.Guid DeviceId, System.Guid? LicenseId, string ProductName, string Version, System.DateTime InstalledAt);
}
