using NUnit.Framework;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Tutorial;

public class ServiceContextTests
{
    private interface IThing { }
    private class Thing : IThing { }

    [Test]
    public void Add_TryGet_And_Get_Return_The_Registered_Service()
    {
        var ctx = new ServiceContext();
        var thing = new Thing();
        ctx.Add<IThing>(thing);

        Assert.IsTrue(ctx.TryGet<IThing>(out var found));
        Assert.AreSame(thing, found);
        Assert.AreSame(thing, ctx.Get<IThing>());
    }

    [Test]
    public void Missing_Service_Returns_False_And_Null()
    {
        var ctx = new ServiceContext();

        Assert.IsFalse(ctx.TryGet<IThing>(out var found));
        Assert.IsNull(found);
        Assert.IsNull(ctx.Get<IThing>());
    }

    [Test]
    public void Add_Null_Is_Ignored_And_Remove_Clear_Drop_Services()
    {
        var ctx = new ServiceContext();
        ctx.Add<IThing>(null);
        Assert.IsNull(ctx.Get<IThing>());

        ctx.Add<IThing>(new Thing());
        ctx.Remove<IThing>();
        Assert.IsNull(ctx.Get<IThing>());

        ctx.Add<IThing>(new Thing());
        ctx.Clear();
        Assert.IsNull(ctx.Get<IThing>());
    }

    // 1.x-style class that implements the context contracts explicitly: must keep compiling.
    private class ExplicitContext : IAchievementContext, ITutorialContext
    {
        bool IAchievementContext.TryGet<T>(out T service) { service = null; return false; }
        T    IAchievementContext.Get<T>() => null;
        bool ITutorialContext.TryGet<T>(out T service)    { service = null; return false; }
        T    ITutorialContext.Get<T>() => null;
        bool IServiceContext.TryGet<T>(out T service)     { service = null; return false; }
        T    IServiceContext.Get<T>() => null;
    }

    [Test]
    public void Explicit_Implementations_Of_The_Context_Interfaces_Still_Compile()
        => Assert.IsNull(((IAchievementContext)new ExplicitContext()).Get<IThing>());

    [Test]
    public void GameContext_Serves_Tutorial_And_Achievements_From_One_Registry()
    {
        var thing = new Thing();
        var ctx = new GameContext().Add<IThing>(thing);   // fluent Add keeps returning GameContext

        ITutorialContext    tutorial     = ctx;
        IAchievementContext achievements = ctx;
        IServiceContext     shared       = ctx;

        Assert.AreSame(thing, tutorial.Get<IThing>());
        Assert.AreSame(thing, achievements.Get<IThing>());
        Assert.IsTrue(shared.TryGet<IThing>(out _));
    }
}
