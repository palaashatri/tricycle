using System;
using System.Windows.Input;
using Xamarin.Forms;

namespace Tricycle.UI.ViewModels
{
    public class TagViewModel : ViewModelBase
    {
        string _key;
        string _value;

        public TagViewModel()
            : this(null, null)
        {
        }

        public TagViewModel(string key, string value)
        {
            _key = key;
            _value = value;

            RemoveCommand = new Command(() => Removed?.Invoke(this));
        }

        public string Key
        {
            get => _key;
            set => SetProperty(ref _key, value);
        }

        public string Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }

        public ICommand RemoveCommand { get; }

        public event Action<TagViewModel> Removed;
    }
}
