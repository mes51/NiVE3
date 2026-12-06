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
using NiVE3.PresetPlugin.Internal.Psd.Enums;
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

        public static readonly DependencyProperty PreviewFlipTypeProperty = DependencyProperty.Register(
            nameof(PreviewFlipType),
            typeof(FlipType),
            typeof(PsdToolSelectDialog),
            new FrameworkPropertyMetadata(FlipType.None, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)
        );

        public FlipType PreviewFlipType
        {
            get { return (FlipType)GetValue(PreviewFlipTypeProperty); }
            set { SetValue(PreviewFlipTypeProperty, value); }
        }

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
            return new PsdToolLayerSelectParameter([..Layers.SelectMany(l => l.ToTrees())], IgnoreForceVisible);
        }
    }

    [UseReactiveProperty]
    partial class LayerPairedPsdLayerTree : BindableBase
    {
        public string LayerName { get; }

        public string PlainName { get; }

        public string ParentGroupName { get; }

        public FlipType[] FlipTypes { get; }

        public LayerPairedPsdLayerTree[] Children { get; }

        public PsdToolLayer PsdLayer { get; }

        public bool HasFlip => FlipTypes.Length > 0;

        [ReactiveProperty]
        public partial bool IsEnabled { get; set; }

        PsdToolLayer[] FlippedLayers { get; }

        public LayerPairedPsdLayerTree(string layerName, string plainName, string parentGroupName, FlipType[] flipTypes, PsdToolLayer psdLayer, PsdToolLayer[] flippedLayers, LayerPairedPsdLayerTree[] children)
        {
            PlainName = plainName;
            LayerName = layerName;
            ParentGroupName = parentGroupName;
            FlipTypes = flipTypes;
            PsdLayer = psdLayer;
            FlippedLayers = flippedLayers;
            Children = children;

            foreach (var c in children)
            {
                c.PropertyChanged += Child_PropertyChanged;
            }
        }

        public PsdLayerTree[] ToTrees()
        {
            return [..FlippedLayers.Prepend(PsdLayer).Select(l => new PsdLayerTree(l.LayerName, PlainName, IsEnabled, [..Children.SelectMany(c => c.ToTrees())]))];
        }

        private void Child_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            RaisePropertyChanged(nameof(Children));
        }

        public static LayerPairedPsdLayerTree[] CreatePairs(PsdLayerTree[] trees, PsdToolLayer[] sameLevelPsdLayer, string parentGroupName)
        {
            var pairs = new List<LayerPairedPsdLayerTree>();
            var flipGroup = sameLevelPsdLayer.ToLookup(l => l.PlainName);
            foreach (var (g, tree) in flipGroup.Select(l => (l, trees.FirstOrDefault(t => t.PlainName == l.Key))))
            {
                var flipTypes = g.SelectMany(l => l.FlipTypes).Distinct().ToArray();
                var normalLayer = g.FirstOrDefault(l => l.IsNotFlip) ?? g.First();

                var children = CreatePairs(tree?.Children ?? [], normalLayer.Children, $"{parentGroupName}/{normalLayer.LayerName}");
                var pair = new LayerPairedPsdLayerTree(normalLayer.LayerName, normalLayer.PlainName, parentGroupName, flipTypes, normalLayer, [..g.Except([normalLayer])], children)
                {
                    IsEnabled = tree?.IsEnabled ?? normalLayer.IsEnabled
                };
                pairs.Add(pair);
            }

            return [..pairs];
        }
    }
}
