using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Jamiras.Services;

namespace Jamiras.ViewModels
{
    /// <summary>
    /// ViewModel for selecting files to read or write.
    /// </summary>
    public class FileDialogViewModel : DialogViewModelBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FileDialogViewModel"/> class.
        /// </summary>
        public FileDialogViewModel()
        {
            Filters = new Dictionary<string, string>();

            // defaults
            AddExtension = true;
            CheckPathExists = true;
        }

        /// <summary>
        /// gets or sets a value indicating whether a file dialog automatically adds an extension to a file name if the user omits an extension.
        /// </summary>
        public bool AddExtension { get; set; }

        /// <summary>
        /// gets or sets a value indicating whether a file dialog displays a warning if the user specifies a file name that does not exist.
        /// </summary>
        /// <remarks>Open pickers only ever return existing files, so this is informational.</remarks>
        public bool CheckFileExists { get; set; }

        /// <summary>
        /// gets or sets a value that specifies whether warnings are displayed if the user types invalid paths and file names.
        /// </summary>
        /// <remarks>The platform picker always validates paths, so this is informational.</remarks>
        public bool CheckPathExists { get; set; }

        /// <summary>
        /// gets or sets a value that specifies the default extension string to use to filter the list of files that are displayed.
        /// </summary>
        public string DefaultExt { get; set; }

        /// <summary>
        /// gets or sets the array of selected files.
        /// </summary>
        public string[] FileNames { get; set; }

        /// <summary>
        /// gets an dictionary of description/extension strings that determine what types of files are displayed.
        /// extension strings should be in the format "*.txt". for multiple extensions, separate with semicolons "*.gif;*.jpg"
        /// </summary>
        public Dictionary<string, string> Filters { get; private set; }

        /// <summary>
        /// gets or sets the initial directory that is displayed by a file dialog.
        /// </summary>
        public string InitialDirectory { get; set; }

        private IStorageProvider GetStorageProvider()
        {
            var window = _dialogService.GetTopMostDialog() ?? _dialogService.MainWindow;
            if (window == null)
                throw new InvalidOperationException("Cannot show file dialog without setting MainWindow");

            return window.StorageProvider;
        }

        private List<FilePickerFileType> GetFileTypes(out FilePickerFileType defaultType)
        {
            defaultType = null;
            if (Filters.Count == 0)
                return null;

            string scan = String.IsNullOrEmpty(DefaultExt) ? null : "*." + DefaultExt.TrimStart('.');

            var fileTypes = new List<FilePickerFileType>();
            foreach (var kvp in Filters)
            {
                var patterns = kvp.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var fileType = new FilePickerFileType(kvp.Key) { Patterns = patterns };
                fileTypes.Add(fileType);

                if (defaultType == null && scan != null && (kvp.Value == scan || kvp.Value == DefaultExt))
                    defaultType = fileType;
            }

            return fileTypes;
        }

        private void InitializeOptions(IStorageProvider storageProvider, PickerOptions options)
        {
            options.Title = DialogTitle;

            if (!String.IsNullOrEmpty(InitialDirectory))
                options.SuggestedStartLocation = DispatcherWait.WaitFor(storageProvider.TryGetFolderFromPathAsync(InitialDirectory));

            if (FileNames != null && FileNames.Length > 0 && !String.IsNullOrEmpty(FileNames[0]))
            {
                options.SuggestedFileName = Path.GetFileName(FileNames[0]);

                var directory = Path.GetDirectoryName(FileNames[0]);
                if (options.SuggestedStartLocation == null && !String.IsNullOrEmpty(directory))
                    options.SuggestedStartLocation = DispatcherWait.WaitFor(storageProvider.TryGetFolderFromPathAsync(directory));
            }
        }

        private DialogResult SetResult(IEnumerable<IStorageItem> items)
        {
            FileNames = items.Select(i => i.TryGetLocalPath()).Where(p => p != null).ToArray();
            DialogResult = (FileNames.Length > 0) ? DialogResult.Ok : DialogResult.Cancel;
            return DialogResult;
        }

        #region OpenFile mode

        /// <summary>
        /// gets or sets an option indicating whether users are able to select multiple files. (applies only to OpenFile mode)
        /// </summary>
        public bool MultiSelect { get; set; }

        /// <summary>
        /// gets or sets whether the read-only check box should be displayed. (applies only to OpenFile mode)
        /// </summary>
        /// <remarks>Not supported by cross-platform pickers; retained for compatibility.</remarks>
        public bool ShowReadOnly { get; set; }

        /// <summary>
        /// gets or sets whether the read-only check box is checked. (applies only to OpenFile mode)
        /// </summary>
        /// <remarks>Not supported by cross-platform pickers; retained for compatibility.</remarks>
        public bool ReadOnlyChecked { get; set; }

        /// <summary>
        /// shows the OpenFileDialog
        /// </summary>
        public DialogResult ShowOpenFileDialog()
        {
            var storageProvider = GetStorageProvider();

            var options = new FilePickerOpenOptions();
            InitializeOptions(storageProvider, options);
            options.AllowMultiple = MultiSelect;
            options.FileTypeFilter = GetFileTypes(out var defaultType);
            options.SuggestedFileType = defaultType;

            return SetResult(DispatcherWait.WaitFor(storageProvider.OpenFilePickerAsync(options)));
        }

        #endregion

        #region SaveFile mode

        /// <summary>
        /// gets or sets whether the user should be prompted to create a file if the user specifies a file that does not exist. (applies only to SaveFile mode)
        /// </summary>
        /// <remarks>Not supported by cross-platform pickers; retained for compatibility.</remarks>
        public bool CreatePrompt { get; set; }

        /// <summary>
        /// gets or sets whether the user should be prompted to overwrite a file if the user specifies a file that already exists. (applies only to SaveFile mode)
        /// </summary>
        public bool OverwritePrompt { get; set; }

        /// <summary>
        /// shows the SaveFileDialog
        /// </summary>
        public DialogResult ShowSaveFileDialog()
        {
            var storageProvider = GetStorageProvider();

            var options = new FilePickerSaveOptions();
            InitializeOptions(storageProvider, options);
            options.ShowOverwritePrompt = OverwritePrompt;
            options.FileTypeChoices = GetFileTypes(out var defaultType);
            options.SuggestedFileType = defaultType;
            if (AddExtension && !String.IsNullOrEmpty(DefaultExt))
                options.DefaultExtension = DefaultExt.TrimStart('.');

            var file = DispatcherWait.WaitFor(storageProvider.SaveFilePickerAsync(options));
            return SetResult(file != null ? new[] { file } : Array.Empty<IStorageItem>());
        }

        #endregion

        #region SelectFolder mode

        /// <summary>
        /// shows the SelectFolderDialog
        /// </summary>
        public DialogResult ShowSelectFolderDialog()
        {
            var storageProvider = GetStorageProvider();

            var options = new FolderPickerOpenOptions();
            InitializeOptions(storageProvider, options);
            options.SuggestedFileName = null;
            options.AllowMultiple = MultiSelect;

            return SetResult(DispatcherWait.WaitFor(storageProvider.OpenFolderPickerAsync(options)));
        }

        #endregion
    }
}
