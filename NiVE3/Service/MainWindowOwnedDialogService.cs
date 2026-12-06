using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using Prism.Dialogs;
using Prism.Ioc;

namespace NiVE3.Service
{
    class MainWindowOwnedDialogService : DialogService
    {
        public MainWindowOwnedDialogService(IContainerExtension containerExtension) : base(containerExtension) { }

        protected override void ConfigureDialogWindowProperties(IDialogWindow window, FrameworkElement dialogContent, IDialogAware viewModel)
        {
            base.ConfigureDialogWindowProperties(window, dialogContent, viewModel);

            if (window.Owner == null)
            {
                window.Owner = Application.Current.MainWindow;
            }
        }
    }
}
