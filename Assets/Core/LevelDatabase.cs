using System;
using System.Collections.Generic;

namespace Shrodinger
{
    [Serializable]
    public sealed class LevelDatabase
    {
        public List<LevelDefinition> Levels = new List<LevelDefinition>();
    }
}
