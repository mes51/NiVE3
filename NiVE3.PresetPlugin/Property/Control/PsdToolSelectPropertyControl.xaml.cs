using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using NiVE3.Plugin.Property.Control;
using NiVE3.PresetPlugin.Internal.Dialog;
using NiVE3.PresetPlugin.Internal.Psd;
using NiVE3.UI.Command;

namespace NiVE3.PresetPlugin.Property.Control
{
    /// <summary>
    /// PsdToolSelectPropertyControl.xaml の相互作用ロジック
    /// </summary>
    partial class PsdToolSelectPropertyControl : PropertyControlBase
    {
        public ICommand SelectCommand { get; }

        public PsdToolSelectPropertyControl(PsdFile psdFile)
        {
            SelectCommand = new ActionCommand(() =>
            {
                var viewModel = ViewModel;
                if (viewModel?.CurrentTimeRawValue is not PsdToolLayerSelectParameter parameter)
                {
                    return;
                }

                var dialog = new PsdToolSelectDialog(psdFile, parameter)
                {
                    Owner = Application.Current.MainWindow
                };
                if (dialog.ShowDialog() ?? false)
                {
                    viewModel.BeginEditCommand.Execute(null);
                    viewModel.CurrentTimeRawValue = dialog.GetParameter();
                    viewModel.EndEditCommand.Execute(null);
                }
            });

            InitializeComponent();
        }
    }
}
