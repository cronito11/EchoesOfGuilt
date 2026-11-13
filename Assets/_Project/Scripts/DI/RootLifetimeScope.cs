using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

public class RootLifetimeScope : LifetimeScope
{
    [SerializeField] private ScoringConfig scoringConfig;
    [SerializeField] private LevelCatalog levelCatalog;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<GameManager>(Lifetime.Singleton);
        builder.RegisterComponentInHierarchy<GameSceneManager>().As<IGameSceneManager>();

        builder.RegisterInstance(scoringConfig);
        builder.RegisterInstance(levelCatalog);
        builder.Register<ScoringManager>(Lifetime.Singleton)
            .AsImplementedInterfaces()
            .AsSelf();
    }
}
public class GameManager
{

}
