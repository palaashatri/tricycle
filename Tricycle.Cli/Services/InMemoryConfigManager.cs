using System;
using Tricycle.IO;

namespace Tricycle.Cli.Services
{
    /// <summary>
    /// A config manager backed by memory, for command-line use where no user config file
    /// is involved.
    /// </summary>
    public sealed class InMemoryConfigManager<T> : IConfigManager<T> where T : class, new()
    {
        T _config;

        public InMemoryConfigManager(T config = null)
        {
            _config = config ?? new T();
        }

        public T Config
        {
            get => _config;
            set
            {
                if (!object.Equals(_config, value))
                {
                    _config = value;

                    ConfigChanged?.Invoke(value);
                }
            }
        }

        public event Action<T> ConfigChanged;

        public void Load()
        {
            ConfigChanged?.Invoke(Config);
        }

        public void Save()
        {
            ConfigChanged?.Invoke(Config);
        }
    }
}
