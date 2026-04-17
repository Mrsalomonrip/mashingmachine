using System;
using BreweryGame.Core;
using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace BreweryGame.Tests.Core;

// Test double — no MonoGame graphics needed
internal class FakeScene : IScene
{
    public event Action<IScene, Vector2?>? OnRequestSceneChange;
    
    public bool WasLoaded { get; private set; }
    public bool WasUnloaded { get; private set; }
    public int UpdateCount { get; private set; }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null) => WasLoaded = true;
    public void Update(GameTime gameTime) => UpdateCount++;
    public void Draw(SpriteBatch spriteBatch) { }
    public void Unload() => WasUnloaded = true;
}

public class SceneManagerTests
{
    [Fact]
    public void SetScene_CallsLoadOnNewScene()
    {
        var manager = new SceneManager();
        var scene = new FakeScene();

        manager.SetScene(scene, content: null!);

        Assert.True(scene.WasLoaded);
    }

    [Fact]
    public void SetScene_CallsUnloadOnPreviousScene()
    {
        var manager = new SceneManager();
        var first = new FakeScene();
        var second = new FakeScene();

        manager.SetScene(first, content: null!);
        manager.SetScene(second, content: null!);

        Assert.True(first.WasUnloaded);
    }

    [Fact]
    public void Update_DelegatesToActiveScene()
    {
        var manager = new SceneManager();
        var scene = new FakeScene();
        manager.SetScene(scene, content: null!);

        manager.Update(new GameTime());

        Assert.Equal(1, scene.UpdateCount);
    }

    [Fact]
    public void Update_WithNoScene_DoesNotThrow()
    {
        var manager = new SceneManager();
        var exception = Record.Exception(() => manager.Update(new GameTime()));
        Assert.Null(exception);
    }

    [Fact]
    public void Draw_WithNoScene_DoesNotThrow()
    {
        var manager = new SceneManager();
        var exception = Record.Exception(() => manager.Draw(null!));
        Assert.Null(exception);
    }
}
