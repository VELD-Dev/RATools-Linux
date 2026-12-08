using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Jamiras.Controls
{
    /// <summary>
    /// Converters used by the field templates.
    /// </summary>
    public static class FieldConverters
    {
        /// <summary>
        /// Gets the <see cref="IDataErrorInfo.Error"/> text of the first value. Bind the second value to
        /// <c>IsValid</c> so the text is refreshed whenever validity changes.
        /// </summary>
        public static readonly IMultiValueConverter ErrorText = new FuncMultiValueConverter<object, string>(GetErrorText);

        /// <summary>
        /// Converts <c>true</c> to <see cref="TextWrapping.Wrap"/>.
        /// </summary>
        public static readonly IValueConverter WrapIfTrue = new FuncValueConverter<bool, TextWrapping>(b => b ? TextWrapping.Wrap : TextWrapping.NoWrap);

        /// <summary>
        /// Converts <c>true</c> to <see cref="TextAlignment.Right"/>.
        /// </summary>
        public static readonly IValueConverter RightIfTrue = new FuncValueConverter<bool, TextAlignment>(b => b ? TextAlignment.Right : TextAlignment.Left);

        private static string GetErrorText(IEnumerable<object> values)
        {
            var errorInfo = values.FirstOrDefault() as IDataErrorInfo;
            if (errorInfo == null)
                return null;

            var error = errorInfo.Error;
            return string.IsNullOrEmpty(error) ? null : error;
        }
    }
}
