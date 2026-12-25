namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// パッケージに付属の画像。CI にはパッケージの中身が無いので、Prefab に入れることのある図形の GUID を持っておく
    /// </summary>
    internal static class PackageImages
    {
        private static readonly HashSet<string> Guids = new()
        {
            // com.unity.2d.sprite: 9-Sliced, Capsule, Circle, CircleMask, Hexagon, IsometricDiamond, Square, Triangle とその枠付き
            "71ebafeef3c03457483266a33ab2b270", "cc35afd292fc349128b36a291fb3a165", "bd3cb4af8406d4436a2ae8c2aafe1f8d", "34587324d412940a79d530020c957dc0",
            "ebe73ca9363db456bacf42c025bb4847", "87aaca0a643d54397ba969dab4fc8875", "4adeaf2d2b1c7417e89f026626d8264f", "16037dbd798344f57a526d53d48f5ead",
            "a9716c16a44a94eed9b5c90fbf4d9bdd", "eed45a33cd08446c8b88325cf82fc52f", "4b2a04fdbe0ef4d8da8f90eaca817cd1", "045b15ec09bba42448d89db77fa6f20a",
            "0d267bc78a0864eb48358689b29ed20a", "48e93eef0688c4a259cb0eddcd8661f7", "db750325989564987a34393247d883b4", "8884154dfe85442a3a3578be807dbcdf",
            "207ee8102dd4143d288186ef0be518ee", "a86470a33a6bf42c4b3595704624658b", "b670ab75dde984907b8570040daa08c5", "5aa8b770bc43046bc8d993d0d5b7f4a5",
            "19fb86013d8c24d6cb8410c0aadf30fa", "311925a002f4447b3a28927169b83ea6", "75f5f34dc1b5347e0b8351032682f224",
            // com.unity.render-pipelines.universal: Sparkle
            "119f93d0bcbf1e743bf5fcf237507d39",
        };

        public static bool Contains(string guid) => Guids.Contains(guid);
    }
}
