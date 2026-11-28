using ModbusMonitor.Licensing;

namespace ModbusMonitor.Tests;

[TestClass]
public sealed class TrialLicenseServiceTests
{
    [TestMethod]
    public void Trial_Starts_Usable()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            var svc = new TrialLicenseService(path, TimeSpan.FromMinutes(5));
            svc.StartSession();
            Assert.AreEqual(LicenseKind.Trial, svc.Current.Kind);
            Assert.IsTrue(svc.Current.CanUseApp);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Activates_Dev_Key_Prefix()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            var svc = new TrialLicenseService(path, TimeSpan.FromSeconds(1));
            Assert.IsTrue(svc.TryActivate("MM-DEV-TEST-KEY", out _));
            Assert.AreEqual(LicenseKind.Licensed, svc.Current.Kind);
            Assert.IsTrue(svc.Current.CanUseApp);
            Assert.IsTrue(svc.Current.IsDevelopmentLicense);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Real_Signed_License_Is_Not_Marked_Development()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            var key = SignedLicenseValidator.Issue("test-customer");
            var svc = new TrialLicenseService(path, TimeSpan.FromSeconds(1));
            Assert.IsTrue(svc.TryActivate(key, out _));
            Assert.AreEqual(LicenseKind.Licensed, svc.Current.Kind);
            Assert.IsFalse(svc.Current.IsDevelopmentLicense);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Rejects_Legacy_Unsigned_Prod_Style_Key()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            var svc = new TrialLicenseService(path, TimeSpan.FromMinutes(5));
            Assert.IsFalse(svc.TryActivate("MM-PROD-LICENSE-01", out var message));
            StringAssert.Contains(message, "Unrecognized");
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Issues_And_Validates_Signed_Key()
    {
        var key = SignedLicenseValidator.Issue("acme");
        Assert.IsTrue(SignedLicenseValidator.TryValidate(key, out var message, out var isDev));
        Assert.IsFalse(isDev);
        StringAssert.Contains(message, "acme");
    }

    [TestMethod]
    public void Deactivate_Clears_Development_License()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            var svc = new TrialLicenseService(path, TimeSpan.FromMinutes(5));
            Assert.IsTrue(svc.TryActivate("MM-DEV-TEST-KEY", out _));
            svc.Deactivate();
            Assert.AreEqual(LicenseKind.Trial, svc.Current.Kind);
            Assert.IsFalse(svc.Current.IsDevelopmentLicense);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Rejects_Unknown_Key_Format()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            var svc = new TrialLicenseService(path, TimeSpan.FromMinutes(5));
            Assert.IsFalse(svc.TryActivate("BAD-KEY-12345", out var message));
            StringAssert.Contains(message, "Unrecognized");
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [TestMethod]
    public void Expired_Trial_Blocks_Use()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mm-license-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{"AccumulatedSeconds":99999,"LicenseKeyHash":null}""");
            var svc = new TrialLicenseService(path, TimeSpan.FromMinutes(1));
            svc.StartSession();
            Assert.AreEqual(LicenseKind.Expired, svc.Current.Kind);
            Assert.IsFalse(svc.Current.CanUseApp);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
