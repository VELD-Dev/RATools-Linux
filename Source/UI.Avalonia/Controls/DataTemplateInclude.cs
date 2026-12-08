using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml;
using System;

namespace Jamiras.Controls
{
    /// <summary>
    /// Includes the templates from a XAML file whose root is a <see cref="DataTemplates"/> element,
    /// the same way <c>StyleInclude</c> includes styles.
    /// </summary>
    /// <example>
    /// &lt;Application.DataTemplates&gt;
    ///   &lt;jamiras:DataTemplateInclude Source="avares://Jamiras.UI.Avalonia/Themes/DataTemplates.axaml" /&gt;
    /// &lt;/Application.DataTemplates&gt;
    /// </example>
    public class DataTemplateInclude : IDataTemplate
    {
        /// <summary>
        /// Gets or sets the URI of the XAML file to include.
        /// </summary>
        public Uri Source { get; set; }

        private DataTemplates Loaded
        {
            get
            {
                if (_loaded == null)
                {
                    if (Source == null)
                        throw new InvalidOperationException("DataTemplateInclude.Source must be set.");

                    _loaded = (DataTemplates)AvaloniaXamlLoader.Load(Source);
                }

                return _loaded;
            }
        }
        private DataTemplates _loaded;

        private IDataTemplate FindTemplate(object data)
        {
            foreach (var template in Loaded)
            {
                if (template.Match(data))
                    return template;
            }

            return null;
        }

        public bool Match(object data)
        {
            return FindTemplate(data) != null;
        }

        public Control Build(object param)
        {
            return FindTemplate(param)?.Build(param);
        }
    }
}
