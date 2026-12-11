using System;
using NUnit.Framework;
using ErccDev.Foundation.Core.Notifications;

public class NotificationServiceTests
{
    // Minimal fake to verify the facade delegates to whatever is set as the default.
    private class FakeNotificationService : INotificationService
    {
        public int    Count;
        public string LastTitle;

        public event Action<NotificationData> OnNotification;

        public void Notify(in NotificationData data)
        {
            Count++;
            LastTitle = data.Title;
            OnNotification?.Invoke(data);
        }
    }

    [Test]
    public void SetDefault_Swaps_The_Implementation()
    {
        var fake = new FakeNotificationService();
        NotificationService.SetDefault(fake);

        Assert.AreSame(fake, NotificationService.Default);
    }

    [Test]
    public void ClearDefault_Restores_Null_Object_Only_For_The_Current_Default()
    {
        var a = new FakeNotificationService();
        var b = new FakeNotificationService();
        NotificationService.SetDefault(a);
        NotificationService.SetDefault(b);

        NotificationService.ClearDefault(a);   // not current: ignored
        Assert.AreSame(b, NotificationService.Default);

        NotificationService.ClearDefault(b);
        Assert.AreNotSame(b, NotificationService.Default);
        Assert.DoesNotThrow(() => NotificationService.Notify("safe"));
    }

    [Test]
    public void SetDefault_And_ClearDefault_Raise_DefaultChanged()
    {
        var fake = new FakeNotificationService();
        int changes = 0;
        void Handler(INotificationService _) => changes++;
        NotificationService.DefaultChanged += Handler;

        NotificationService.SetDefault(fake);
        NotificationService.ClearDefault(fake);

        NotificationService.DefaultChanged -= Handler;
        Assert.AreEqual(2, changes);
    }

    [Test]
    public void SetDefault_Ignores_Null()
    {
        var fake = new FakeNotificationService();
        NotificationService.SetDefault(fake);
        NotificationService.SetDefault(null);

        Assert.AreSame(fake, NotificationService.Default);
    }

    [Test]
    public void Notify_Overload_Delegates_To_Default()
    {
        var fake = new FakeNotificationService();
        NotificationService.SetDefault(fake);

        NotificationService.Notify("Coins", "+500", null, NotificationCategory.Reward);

        Assert.AreEqual(1, fake.Count);
        Assert.AreEqual("Coins", fake.LastTitle);
    }

    [Test]
    public void Notify_Struct_Overload_Delegates_To_Default()
    {
        var fake = new FakeNotificationService();
        NotificationService.SetDefault(fake);

        NotificationService.Notify(new NotificationData("Direct"));

        Assert.AreEqual(1, fake.Count);
        Assert.AreEqual("Direct", fake.LastTitle);
    }
}
