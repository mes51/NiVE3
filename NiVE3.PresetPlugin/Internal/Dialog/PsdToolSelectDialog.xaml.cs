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
using System.Windows.Shapes;
using NiVE3.PresetPlugin.Internal.Mvvm;
using NiVE3.PresetPlugin.Internal.Psd;
using NiVE3.PresetPlugin.Property;
using NiVE3.UI.Command;
using NiVE3.SourceGenerator.ReactivePropertyGenerator;
using NiVE3.PresetPlugin.Internal.Psd.Structs.Layer;
using System.ComponentModel;

namespace NiVE3.PresetPlugin.Internal.Dialog
{
    /// <summary>
    /// PsdToolSelectDialog.xaml の相互作用ロジック
    /// </summary>
    partial class PsdToolSelectDialog : Window
    {
        public static readonly DependencyProperty PreviewImageProperty = DependencyProperty.Register(
            nameof(PreviewImage),
            typeof(WriteableBitmap),
            typeof(PsdToolSelectDialog),
            new FrameworkPropertyMetadata(null)
        );

        public static readonly DependencyProperty IgnoreForceVisibleProperty = DependencyProperty.Register(
            nameof(IgnoreForceVisible),
            typeof(bool),
            typeof(PsdToolSelectDialog),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, static (_, e) => System.Diagnostics.Debug.WriteLine(e))
        );

        public static readonly DependencyProperty LayersProperty = DependencyProperty.Register(
            nameof(Layers),
            typeof(LayerPairedPsdLayerTree[]),
            typeof(PsdToolSelectDialog),
            new FrameworkPropertyMetadata(Array.Empty<LayerPairedPsdLayerTree>())
        );

        public LayerPairedPsdLayerTree[] Layers
        {
            get { return (LayerPairedPsdLayerTree[])GetValue(LayersProperty); }
            set { SetValue(LayersProperty, value); }
        }

        public bool IgnoreForceVisible
        {
            get { return (bool)GetValue(IgnoreForceVisibleProperty); }
            set { SetValue(IgnoreForceVisibleProperty, value); }
        }

        public WriteableBitmap PreviewImage
        {
            get { return (WriteableBitmap)GetValue(PreviewImageProperty); }
            set { SetValue(PreviewImageProperty, value); }
        }

        public ICommand OKCommand { get; }

        public PsdToolSelectDialog(PsdFile psdFile, PsdToolLayerSelectParameter parameter)
        {
            OKCommand = new ActionCommand(() =>
            {
                DialogResult = true;
                Close();
            });

            IgnoreForceVisible = parameter.IgnoreForceVisible;
            Layers = LayerPairedPsdLayerTree.CreatePairs(parameter.Layers, psdFile.LayerAndMaskInformation.LayerInfo.GetPsdToolLayer(), "Root");

            InitializeComponent();
        }

        public PsdToolLayerSelectParameter GetParameter()
        {
            return new PsdToolLayerSelectParameter([..Layers.Select(l => l.ToTree())], IgnoreForceVisible);
        }
    }

    [UseReactiveProperty]
    partial class LayerPairedPsdLayerTree : BindableBase
    {
        public string LayerName { get; }

        public string PlainName { get; }

        [ReactiveProperty]
        public partial bool IsEnabled { get; set; }

        public PsdToolLayer PsdLayer { get; }

        public string ParentGroupName { get; }

        public LayerPairedPsdLayerTree[] Children { get; }

        public LayerPairedPsdLayerTree(string layerName, string plainName, PsdToolLayer psdLayer, string parentGroupName, LayerPairedPsdLayerTree[] children)
        {
            PlainName = plainName;
            LayerName = layerName;
            PsdLayer = psdLayer;
            ParentGroupName = parentGroupName;
            Children = children;

            foreach (var c in children)
            {
                c.PropertyChanged += Child_PropertyChanged;
            }
        }

        public PsdLayerTree ToTree()
        {
            return new PsdLayerTree(LayerName, PlainName, IsEnabled, [..Children.Select(c => c.ToTree())]);
        }

        private void Child_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            RaisePropertyChanged(nameof(Children));
        }

        public static LayerPairedPsdLayerTree[] CreatePairs(PsdLayerTree[] trees, PsdToolLayer[] sameLevelPsdLayer, string parentGroupName)
        {
            var pairs = new List<LayerPairedPsdLayerTree>();
            foreach (var (layerInfo, tree) in sameLevelPsdLayer.Select(l => (l, trees.FirstOrDefault(t => t.LayerName == l.LayerName))))
            {
                var children = CreatePairs(tree?.Children ?? [], layerInfo.Children, $"{parentGroupName}/{layerInfo.LayerName}");
                var pair = new LayerPairedPsdLayerTree(layerInfo.LayerName, layerInfo.PlainName, layerInfo, parentGroupName, children)
                {
                    IsEnabled = tree?.IsEnabled ?? layerInfo.IsEnabled
                };
                pairs.Add(pair);
            }

            return [..pairs];
        }
    }
}
