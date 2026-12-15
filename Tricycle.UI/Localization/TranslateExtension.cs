using System;
using Xamarin.Forms.Xaml;

namespace Tricycle.UI.Localization
{
    /// <summary>
    /// Resolves a localized string in XAML, for example
    /// <c>{localization:Translate Key=Source}</c>.
    /// </summary>
    [Xamarin.Forms.ContentProperty(nameof(Key))]
    public class TranslateExtension : IMarkupExtension
    {
        public string Key { get; set; }

        public object ProvideValue(IServiceProvider serviceProvider)
        {
            return Strings.Get(Key);
        }
    }
}
