using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DryIoc.ImTools;
using GongSolutions.Wpf.DragDrop;
using Microsoft.Win32;
using NiVE3.Config;
using NiVE3.Data.Clipboard;
using NiVE3.Data.Json.Project;
using NiVE3.Image;
using NiVE3.Image.Drawing;
using NiVE3.Model;
using NiVE3.Model.UI;
using NiVE3.Mvvm;
using NiVE3.Numerics;
using NiVE3.Plugin.Interfaces;
using NiVE3.Plugin.Interfaces.RendererParams;
using NiVE3.Plugin.ValueObject;
using NiVE3.Shared.Extension;
using NiVE3.SourceGenerator.ReactivePropertyGenerator;
using NiVE3.SourceGenerator.ViewModelWireGenerator;
using NiVE3.Util;
using NiVE3.ValueObject;
using NiVE3.View.Command;
using NiVE3.View.Dialog;
using NiVE3.View.Dock;
using NiVE3.View.Primitive;
using NiVE3.View.Resource;
using NiVE3.ViewModel.Dialog;
using NiVE3.ViewModel.TimelineEditing;
using NiVE3.ViewModel.Visualize;
using Prism.Commands;
using Prism.Dialogs;

namespace NiVE3.ViewModel
{
    [PaneLocation(PaneLocation.Bottom)]
    [UseReactiveProperty]
    [ViewModelWireable(nameof(WiringModel), WithInitializeProperty = true)]
    [ManualViewModelWireable(nameof(CompositionModel), nameof(BindComposition), nameof(UnbindComposition), WithInitializeProperty = true)]
    partial class TimelineViewModel : PaneViewModelBase, IDropTarget
    {
        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial Guid CompositionId { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial string Name { get; set; } = "";

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial double FrameRate { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial Time FrameDuration { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial Time Duration { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel))]
        public partial Time TimeBarRange { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel))]
        public partial Time TimeBarRangeStart { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel))]
        public partial Time CurrentTime { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial Time WorkareaBegin { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial Time WorkareaEnd { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial bool IsEnableShy { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial bool IsEnableFrameBlend { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial bool IsEnableMotionBlur { get; set; }

        [ReactiveProperty]
        [ManualWire(nameof(CompositionModel), IsOneWay = true)]
        public partial ObservableCollection<Marker> CompositionMarkers { get; set; } = [];

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerNumberColumnWidth))]
        public partial double LayerNumberColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerNameColumnWidth))]
        public partial double LayerNameColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerCommentColumnWidth))]
        public partial double LayerCommentColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerSwitchColumnWidth))]
        public partial double LayerSwitchColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineModeColumnWidth))]
        public partial double ModeColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineTrackMatteColumnWidth))]
        public partial double TrackMatteColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineParentLayerColumnWidth))]
        public partial double ParentLayerColumnWidth { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineAVSwitchColumnVisible))]
        public partial bool IsAVSwitchColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineTagColumnVisible))]
        public partial bool IsTagColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerNumberColumnVisible))]
        public partial bool IsLayerNumberColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerCommentColumnVisible))]
        public partial bool IsLayerCommentColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineLayerSwitchColumnVisible))]
        public partial bool IsLayerSwitchColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineModeColumnVisible))]
        public partial bool IsModeColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineTrackMatteColumnVisible))]
        public partial bool IsTrackMatteColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.TimelineParentLayerColumnVisible))]
        public partial bool IsParentLayerColumnVisible { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState))]
        public partial Guid? LastSelectedLayerId { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState), BindTargetName = nameof(ViewStateModel.SelectedLayerIds))]
        public partial ObservableCollection<Guid>? SelectedLayerIdsForPreview { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState))]
        public partial Guid? CurrentEditingCompositionId { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState))]
        public partial int LastSelectedObjectHashCode { get; set; }

        [ReactiveProperty]
        [NeedWire(nameof(ViewState))]
        public partial string SelectedTextLayerText { get; set; } = "";

        public CompositionModel? CompositionModel
        {
            get;
            set
            {
                if (field == value)
                {
                    return;
                }

                if (field != null)
                {
                    UnbindComposition();
                    Layers = null;
                    SelectedLayers = null;
                    if (CurrentEditingCompositionId == field.CompositionId)
                    {
                        CurrentEditingCompositionId = null;
                        LastSelectedLayerId = null;
                        SelectedLayerIdsForPreview = null;
                    }
                    field.PropertyChanged -= CompositionModel_PropertyChanged;
                }
                SetProperty(ref field, value);
                if (value != null)
                {
                    BindComposition();
                    var trackMatteCollectionView = value.Layers.CreateViewCollection(m => new LayerModelProxy(m));
                    var parentLayerCollectionView = value.Layers.CreateViewCollection(m => new LayerModelProxy(m));
                    Layers = value.Layers.CreateViewCollection(m =>
                    {
                        var vm = new LayerViewModel(m, ViewState, EventHubModel, trackMatteCollectionView, parentLayerCollectionView);
                        vm.LayerSwitchChangeRequest += LayerViewModel_LayerSwitchChangeRequest;
                        vm.BlendModeChangeRequest += LayerViewModel_BlendModeChangeRequest;
                        vm.TrackMatteLayerChangeRequest += LayerViewModel_TrackMatteLayerChangeRequest;
                        vm.TrackMatteModeChangeRequest += ViewModel_TrackMatteModeChangeRequest;
                        vm.ParentLayerChangeRequest += ViewModel_ParentLayerChangeRequest;
                        vm.CheckCycledParentLayerRequest += ViewModel_CheckCycledParentLayerRequest;
                        vm.SelectItemChanged += ViewModel_SelectItemChanged;
                        return vm;
                    });
                    SelectedLayers = [];
                    value.PropertyChanged += CompositionModel_PropertyChanged;
                }
            }
        }

        [ReactiveProperty]
        public partial Time TimelineScrollBarMax { get; set; }

        public ObservableCollectionView<LayerModel, LayerViewModel>? Layers
        {
            get;
            set
            {
                if (field != null)
                {
                    field.CollectionChanged -= Layers_CollectionChanged;
                }
                SetProperty(ref field, value);
                if (value != null)
                {
                    value.CollectionChanged += Layers_CollectionChanged;
                }
            }
        }

        public ObservableCollection<LayerViewModel>? SelectedLayers
        {
            get;
            set
            {
                if (field != null)
                {
                    field.CollectionChanged -= SelectedLayers_CollectionChanged;
                }
                if (value != null)
                {
                    value.CollectionChanged += SelectedLayers_CollectionChanged;
                }
                SetProperty(ref field, value);
            }
        }

        [ReactiveProperty]
        public partial bool IsScrubbing { get; set; }

        [ReactiveProperty]
        public partial Dictionary<string, List<EffectItem>> GroupedEffects { get; set; } = [];

        [ReactiveProperty]
        public partial ProceduralInputItem[] ProceduralInputItems { get; set; } = [];

        public ICommand ChangeEnableShyCommand { get; }

        public ICommand ChangeEnableFrameBlendCommand { get; }

        public ICommand ChangeEnableMotionBlurCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.BeginEditNameGesture))]
        public ICommand BeginEditNameCommand { get; }

        public ICommand ChangeWorkareaCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddSolidLayerGesture))]
        public ICommand AddSolidLayerCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.DeleteItemGesture))]
        public ICommand DeleteCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.CutItemGesture))]
        public ICommand CutCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.CopyItemGesture))]
        public ICommand CopyCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.PasteItemGesture))]
        public ICommand PasteCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.DuplicateItemGesture))]
        public ICommand DuplicateCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.SelectAllGesture))]
        public ICommand SelectAllCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddKeyFrameGesture))]
        public ICommand AddKeyFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ResetPropertyGesture))]
        public ICommand ResetPropertyCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.SplitLayerGesture))]
        public ICommand SplitLayerCommand { get; }

        public ICommand ChangeCurrentTimeCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddShapeLayerGesture))]
        public ICommand AddShapeCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddCameraLayerGesture))]
        public ICommand AddCameraCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddLightLayerGesture))]
        public ICommand AddLightCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddNullObjectLayerGesture))]
        public ICommand AddNullObjectCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddTextLayerGesture))]
        public ICommand AddTextCommand { get; }

        public ICommand AddProceduralFootageCommand { get; }

        public ICommand AddEffectCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddRectangleMaskGesture))]
        public ICommand AddRectangleMaskCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddEllipseMaskGesture))]
        public ICommand AddEllipseMaskCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddBezierMaskGesture))]
        public ICommand AddBezierMaskCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveLayerOrderUpGesture))]
        public ICommand MoveLayerOrderUpCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveLayerOrderDownGesture))]
        public ICommand MoveLayerOrderDownCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ChangeLayerTagsRandomlyGesture))]
        public ICommand ChangeLayerTagsRandomlyCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveInPointToIndicatorGesture))]
        public ICommand MoveInPointToIndicatorCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveOutPointToIndicatorGesture))]
        public ICommand MoveOutPointToIndicatorCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveSourceStartPointToIndicatorBaseInPointGesture))]
        public ICommand MoveSourceStartPointToIndicatorBaseInPointCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveSourceStartPointToIndicatorBaseOutPointGesture))]
        public ICommand MoveSourceStartPointToIndicatorBaseOutPointCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ShiftSourceStartPointToNextFrameGesture))]
        public ICommand ShiftSourceStartPointToNextFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ShiftSourceStartPointToPreviousFrameGesture))]
        public ICommand ShiftSourceStartPointToPreviousFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ShiftSourceStartPointToNext10FrameGesture))]
        public ICommand ShiftSourceStartPointToNext10FrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ShiftSourceStartPointToPrevious10FrameGesture))]
        public ICommand ShiftSourceStartPointToPrevious10FrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.OpenCompositionSettingGesture))]
        public ICommand CompositionSettingCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.OpenRenderSettingGesture))]
        public ICommand OpenRenderSettingCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToNextFrameGesture))]
        public ICommand MoveIndicatorToNextFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToPreviousFrameGesture))]
        public ICommand MoveIndicatorToPreviousFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToNext10FrameGesture))]
        public ICommand MoveIndicatorToNext10FrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToPrevious10FrameGesture))]
        public ICommand MoveIndicatorToPrevious10FrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToCompositionBeginGesture))]
        public ICommand MoveIndicatorToCompositionBeginCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToCompositionEndGesture))]
        public ICommand MoveIndicatorToCompositionEndCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToSelectLayerInPointGesture))]
        public ICommand MoveIndicatorToSelectLayerInPointCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveIndicatorToSelectLayerOutPointGesture))]
        public ICommand MoveIndicatorToSelectLayerOutPointCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.PlayOrStopGesture))]
        public ICommand PlayOrStopCommand { get; set; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ChangeLayerPlayRateGesture))]
        public ICommand PlayRateChangeCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.ChangeLayerFreezeFrameGesture))]
        public ICommand ChangeLayerFreezeFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.GenerateAudioLevelValueKeyFrameGesture))]
        public ICommand GenerateAudioLevelValueKeyFrameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveWorkareaBeginToIndicatorGesture))]
        public ICommand MoveWorkareaBeginToIndicatorCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.MoveWorkareaEndToIndicatorGesture))]
        public ICommand MoveWorkareaEndToIndicatorCommand { get; }

        public ICommand MoveMarkerCommand { get; }

        public ICommand AddMarkerCommand { get; }

        public ICommand DeleteMarkerCommand { get; }

        public ICommand EditMarkerNameCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.AddMarkerToCurrentTimeGesture))]
        public ICommand AddMarkerToCurrentTimeCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.SavePresetGesture))]
        public ICommand SavePresetCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.LoadPresetGesture))]
        public ICommand LoadPresetCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.PrecomposeGesture))]
        public ICommand PrecomposeCommand { get; }

        [ShortcutGesture(nameof(ShortcutKeySetting.SaveCurrentFrameGesture))]
        public ICommand SaveCurrentTimeFrameCommand { get; }

        WeakEventPublisher<EventArgs> CurrentTimeChangeByUserPublisher { get; } = new WeakEventPublisher<EventArgs>();
        public event EventHandler<EventArgs> CurrentTimeChangeByUser
        {
            add { CurrentTimeChangeByUserPublisher.Subscribe(value); }
            remove { CurrentTimeChangeByUserPublisher.Unsubscribe(value); }
        }

        WeakEventPublisher<EventArgs> FocusRequestPublisher { get; } = new WeakEventPublisher<EventArgs>();
        public event EventHandler<EventArgs> FocusRequest
        {
            add { FocusRequestPublisher.Subscribe(value); }
            remove { FocusRequestPublisher.Unsubscribe(value); }
        }

        object[]? SelectedTargetTree { get; set; }

        IViewModelShortcutCommand? SelectedShortcutCommandTarget => SelectedTargetTree?.Skip(1)?.FirstOrDefault() as IViewModelShortcutCommand;

        IPreviewInteractionTarget? SelectedPreviewInteractionTarget => SelectedTargetTree?.First() as IPreviewInteractionTarget;

        SelectItemType SelectedItemType { get; set; }

        ViewStateModel ViewState { get; }

        EffectListStateModel EffectListStateModel { get; }

        ProceduralInputListModel ProceduralInputListModel { get; }

        AudioPlayerModel AudioPlayerModel { get; }

        HistoryModel HistoryModel { get; }

        EventHubModel EventHubModel { get; }

        ApplicationModel ApplicationModel { get; }

        IDialogService DialogService { get; }

        bool IsUsingTool { get; set; }

        bool IsEditingDuration { get; set; }

        bool IsEditingAny => IsUsingTool || IsEditingDuration;

        PreviewManipulationStateBase? PreviewManipulation { get; set; }

        DurationManipulationStateBase? DurationManipulation { get; set; }

        public TimelineViewModel(ViewStateModel viewState, EffectListStateModel effectListStateModel, ProceduralInputListModel proceduralInputListModel, AudioPlayerModel audioPlayerModel, HistoryModel historyModel, EventHubModel eventHubModel, ApplicationModel applicationModel, IDialogService dialogService)
        {
            ViewState = viewState;
            EffectListStateModel = effectListStateModel;
            ProceduralInputListModel = proceduralInputListModel;
            AudioPlayerModel = audioPlayerModel;
            HistoryModel = historyModel;
            EventHubModel = eventHubModel;
            ApplicationModel = applicationModel;
            DialogService = dialogService;
            Title = LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Timeline_EmptyTitle);
            SelectedLayers = [];

            foreach (var e in effectListStateModel.Effects)
            {
                if (!GroupedEffects.TryGetValue(e.Category, out var value))
                {
                    value = [];
                    GroupedEffects.Add(e.Category, value);
                }

                value.Add(e);
            }

            ProceduralInputItems = proceduralInputListModel.ProceduralFootageItems;

            WiringModel();

            eventHubModel.BeginUseToolRequest += EventHubModel_BeginUseToolRequest;
            eventHubModel.MoveLayersByToolRequest += EventHubModel_MoveLayersByToolRequest;
            eventHubModel.AbortUseToolRequest += EventHubModel_AbortUseToolRequest;
            eventHubModel.KeyDownWhenUsingTool += EventHubModel_KeyDownWhenUsingTool;
            eventHubModel.KeyUpWhenUsingTool += EventHubModel_KeyUpWhenUsingTool;
            eventHubModel.AddEffectToSelectedLayers += EventHubModel_AddEffectToSelectedLayers;
            eventHubModel.BeginEditDurationRequest += EventHubModel_BeginEditDurationRequest;
            eventHubModel.UpdateDurationRequest += EventHubModel_UpdateDurationRequest;
            eventHubModel.AbortEditDurationRequest += EventHubModel_AbortEditDurationRequest;
            eventHubModel.TextDefaultStyleChangeRequest += EventHubModel_TextDefaultStyleChangeRequest;
            eventHubModel.RenderPreviewInteractionRequest += EventHubModel_RenderPreviewInteractionRequest;
            eventHubModel.BeginTextEdit += EventHubModel_BeginTextEdit;
            eventHubModel.EndTextEdit += EventHubModel_EndTextEdit;
            eventHubModel.TextEditing += EventHubModel_TextEditing;
            historyModel.HistoryChanged += HistoryModel_HistoryChanged;
            PropertyChanged += TimelineViewModel_PropertyChanged;
            PaneSelected += TimelineViewModel_PaneSelected;

            ChangeEnableShyCommand = new DelegateCommand(() => CompositionModel?.ChangeEnableShy(), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            ChangeEnableFrameBlendCommand = new DelegateCommand(() => CompositionModel?.ChangeEnableFrameBlend(), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            ChangeEnableMotionBlurCommand = new DelegateCommand(() => CompositionModel?.ChangeEnableMotionBlur(), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            BeginEditNameCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget == null && SelectedLayers != null && SelectedLayers.Count > 0 && SelectedLayers.First().BeginEditNameCommand.CanExecute(null))
                {
                    SelectedLayers.First().BeginEditNameCommand.Execute(null);
                }
                else
                {
                    var targetChild = (SelectedShortcutCommandTarget as INameEditableParentViewModel)?.TargetChild;
                    if (targetChild?.BeginEditNameCommand?.CanExecute(null) ?? false)
                    {
                        targetChild.BeginEditNameCommand.Execute(null);
                    }
                }
            }, () => SelectedShortcutCommandTarget != null || (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => SelectedShortcutCommandTarget)
                .ObservesProperty(() => SelectedLayers!.Count); // NOTE: ここは実際には値を参照せず、式木を受け取るだけなので!の使用を許可する

            ChangeWorkareaCommand = new DelegateCommand<Tuple<Time, Time>>(t => CompositionModel?.ChangeWorkarea(t.Item1, t.Item2));

            AddSolidLayerCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || Layers == null || SelectedLayers == null)
                {
                    return;
                }

                if (SelectedLayers.Count > 0)
                {
                    CompositionModel.AddSolid(Layers.IndexOf(SelectedLayers.First()) + 1);
                }
                else
                {
                    CompositionModel.AddSolid(Layers.Count);
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            DeleteCommand = new DelegateCommand(() =>
            {
                using var checker = CycleChecker.StartCheck();

                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.DeleteCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (SelectedLayers != null && SelectedLayers.Count > 0 && SelectedLayers.All(l => l.EditingParameter == EditingLayerParameter.None))
                    {
                        var ids = SelectedLayers.Select(l => l.LayerId).ToArray();
                        CompositionModel?.DeleteLayers(ids);
                        SelectedLayers.Clear();
                        FocusRequestPublisher.Publish(this, EventArgs.Empty);
                    }
                }
            }, () => CompositionModel != null && SelectedItemType != SelectItemType.None)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedItemType);

            CutCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.CutCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1 && SelectedLayers.Any(l => l.EditingParameter != EditingLayerParameter.None))
                    {
                        return;
                    }

                    var ids = SelectedLayers.Select(l => l.LayerId).ToArray();
                    var copyData = CompositionModel.CutLayers(ids);
                    ClipboardUtil.SetData(copyData);
                    SelectedLayers.Clear();
                    FocusRequestPublisher.Publish(this, EventArgs.Empty);
                }
            }, () => CompositionModel != null && SelectedItemType != SelectItemType.None)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedItemType);

            CopyCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.CopyCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1 && SelectedLayers.Any(l => l.EditingParameter != EditingLayerParameter.None))
                    {
                        return;
                    }

                    var ids = SelectedLayers.Select(l => l.LayerId).ToArray();
                    ClipboardUtil.SetData(CompositionModel.CopyLayers(ids));
                }
            }, () => CompositionModel != null && SelectedItemType != SelectItemType.None)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedItemType);

            PasteCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.PasteCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1 && SelectedLayers.Any(l => l.EditingParameter != EditingLayerParameter.None))
                    {
                        return;
                    }

                    var layerData = ClipboardUtil.GetData<LayerData>(CopyDataType.Layer);
                    if (layerData != null)
                    {
                        CompositionModel.PasteLayers(layerData, LastSelectedLayerId);
                        return;
                    }
                    
                    var effectData = ClipboardUtil.GetData<EffectData>(CopyDataType.Effect);
                    if (effectData != null)
                    {
                        CompositionModel.PasteEffects(effectData, [..SelectedLayers.Select(l => l.LayerId)]);
                    }

                    var maskData = ClipboardUtil.GetData<MaskData>(CopyDataType.Mask);
                    if (maskData != null)
                    {
                        CompositionModel.PasteMasks(maskData, [.. SelectedLayers.Select(l => l.LayerId)]);
                    }
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            DuplicateCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.DuplicateCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1 && SelectedLayers.Any(l => l.EditingParameter != EditingLayerParameter.None))
                    {
                        return;
                    }

                    var ids = SelectedLayers.Select(l => l.LayerId).ToArray();
                    CompositionModel.DuplicateLayers(ids, LastSelectedLayerId);
                }
            }, () => CompositionModel != null && SelectedItemType != SelectItemType.None)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedItemType);

            SelectAllCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.SelectAllCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (CompositionModel == null || Layers == null || Layers.Count < 1)
                    {
                        return;
                    }

                    CurrentEditingCompositionId = CompositionModel?.CompositionId;
                    SelectedLayers?.Clear();
                    foreach (var layer in Layers)
                    {
                        SelectLayer(layer.LayerId, true);
                    }
                    LastSelectedLayerId = Layers[0].LayerId;
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddKeyFrameCommand = new DelegateCommand(() => SelectedShortcutCommandTarget?.AddKeyFrameCommand?.Execute(SelectedItemType), () => CompositionModel != null && (SelectedItemType == SelectItemType.Property || SelectedItemType == SelectItemType.PropertyGroup))
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedItemType);

            ResetPropertyCommand = new DelegateCommand(() => SelectedShortcutCommandTarget?.ResetPropertyCommand?.Execute(SelectedItemType), () => CompositionModel != null && (SelectedItemType == SelectItemType.Property || SelectedItemType == SelectItemType.PropertyGroup))
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedItemType);

            SplitLayerCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Any(l => l.EditingParameter != EditingLayerParameter.None))
                {
                    return;
                }

                var targetLayers = SelectedLayers.Count > 0 ? SelectedLayers.AsEnumerable() : (Layers ?? Enumerable.Empty<LayerViewModel>());
                var ids = targetLayers.Select(l => l.LayerId).ToArray();
                if (ids.Length > 0)
                {
                    CompositionModel.SplitLayers(ids, CurrentTime);
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            ChangeCurrentTimeCommand = new DelegateCommand(() => CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty));

            AddShapeCommand = new DelegateCommand(() => CompositionModel?.AddShape(GetFirstSelectedLayerIndex()), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddCameraCommand = new DelegateCommand(() => CompositionModel?.AddCamera(GetFirstSelectedLayerIndex()), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddLightCommand = new DelegateCommand(() => CompositionModel?.AddLight(GetFirstSelectedLayerIndex()), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddNullObjectCommand = new DelegateCommand(() => CompositionModel?.AddNullObject(GetFirstSelectedLayerIndex()), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddTextCommand = new DelegateCommand(() => CompositionModel?.AddText(GetFirstSelectedLayerIndex()), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddProceduralFootageCommand = new DelegateCommand<ProceduralInputItem>(item =>
            {
                if (CompositionModel == null)
                {
                    return;
                }

                CompositionModel.InsertLayers(item.FootageId, GetFirstSelectedLayerIndex());
            }, _ => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddEffectCommand = new DelegateCommand<EffectItem>(effectItem =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.AddEffectsToLayers([..SelectedLayers.Select(l => l.LayerId)], [effectItem.PluginId]);
            }, _ => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            AddRectangleMaskCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.AddShapedMaskToLayers([..SelectedLayers.Select(l => l.LayerId)], MaskShapeType.Rectangle);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            AddEllipseMaskCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.AddShapedMaskToLayers([..SelectedLayers.Select(l => l.LayerId)], MaskShapeType.Ellipse);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            AddBezierMaskCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.AddBezierMaskToLayers([..SelectedLayers.Select(l => l.LayerId)]);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveLayerOrderUpCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || Layers == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                var firstLayer = SelectedLayers.OrderBy(Layers.IndexOf).First();
                var newIndex = Math.Clamp(Layers.IndexOf(firstLayer) - 1, 0, Layers.Count - 1);
                CompositionModel.MoveLayers([..SelectedLayers.Select(l => l.LayerId)], firstLayer.LayerId, newIndex);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveLayerOrderDownCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || Layers == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                var lastLayer = SelectedLayers.OrderBy(Layers.IndexOf).First();
                var newIndex = Math.Clamp(Layers.IndexOf(lastLayer) + 1, 0, Layers.Count - 1);
                CompositionModel.MoveLayers([.. SelectedLayers.Select(l => l.LayerId)], lastLayer.LayerId, newIndex);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            ChangeLayerTagsRandomlyCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.ChangeLayerTagsRandomly([..SelectedLayers.Select(l => l.LayerId)]);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveInPointToIndicatorCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerInPoint([.. SelectedLayers.Select(l => l.LayerId)], CurrentTime);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveOutPointToIndicatorCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerOutPoint([.. SelectedLayers.Select(l => l.LayerId)], CurrentTime);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveSourceStartPointToIndicatorBaseInPointCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerSourceStartPointToInPoint([..SelectedLayers.Select(l => l.LayerId)], CurrentTime);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveSourceStartPointToIndicatorBaseOutPointCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerSourceStartPointToOutPoint([..SelectedLayers.Select(l => l.LayerId)], CurrentTime);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            ShiftSourceStartPointToNextFrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerSourceStartPoint([..SelectedLayers.Select(l => l.LayerId)], FrameDuration);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            ShiftSourceStartPointToPreviousFrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerSourceStartPoint([..SelectedLayers.Select(l => l.LayerId)], -FrameDuration);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            ShiftSourceStartPointToNext10FrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerSourceStartPoint([..SelectedLayers.Select(l => l.LayerId)], FrameDuration * 10.0);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            ShiftSourceStartPointToPrevious10FrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                CompositionModel.MoveLayerSourceStartPoint([..SelectedLayers.Select(l => l.LayerId)], FrameDuration * -10.0);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            CompositionSettingCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null)
                {
                    return; 
                }

                var param = new DialogParameters
                {
                    { nameof(CompositionSettingViewModel.Name), CompositionModel.Name },
                    { nameof(CompositionSettingViewModel.Width), CompositionModel.Width },
                    { nameof(CompositionSettingViewModel.Height), CompositionModel.Height },
                    { nameof(CompositionSettingViewModel.FrameRate), CompositionModel.FrameRate },
                    { nameof(CompositionSettingViewModel.Duration), CompositionModel.Duration },
                    { nameof(CompositionSettingViewModel.IsRetentionFrameRate), CompositionModel.IsRetentionFrameRate },
                    { nameof(CompositionSettingViewModel.ApplyToneMappingWhenNested), CompositionModel.ApplyToneMappingWhenNested },
                    { nameof(CompositionSettingViewModel.ShutterAngle), CompositionModel.ShutterAngle },
                    { nameof(CompositionSettingViewModel.ShutterPhase), CompositionModel.ShutterPhase },
                    { nameof(CompositionSettingViewModel.MotionBlurSampleCount), CompositionModel.MotionBlurSampleCount },
                    { CompositionSettingViewModel.SelectedRendererPluginId, CompositionModel.RendererPluginId },
                    { CompositionSettingViewModel.SelectedToneMapperPluginId, CompositionModel.ToneMapperPluginId }
                };
                if (CompositionModel.RendererSetting != null)
                {
                    param.Add(nameof(CompositionSettingViewModel.RendererSetting), CompositionModel.RendererSetting);
                }
                if (CompositionModel.ToneMapperSetting != null)
                {
                    param.Add(nameof(CompositionSettingViewModel.ToneMapperSetting), CompositionModel.ToneMapperSetting);
                }
                IDialogResult? result = null;
                DialogService.ShowDialog(nameof(CompositionSettingView), param, r => result = r);
                if (result?.Result == ButtonResult.OK)
                {
                    CompositionModel.ChangeCompositionSetting(
                        result.Parameters.GetValue<string>(nameof(CompositionSettingViewModel.Name)),
                        result.Parameters.GetValue<int>(nameof(CompositionSettingViewModel.Width)),
                        result.Parameters.GetValue<int>(nameof(CompositionSettingViewModel.Height)),
                        result.Parameters.GetValue<double>(nameof(CompositionSettingViewModel.FrameRate)),
                        result.Parameters.GetValue<Time>(nameof(CompositionSettingViewModel.Duration)),
                        result.Parameters.GetValue<bool>(nameof(CompositionSettingViewModel.IsRetentionFrameRate)),
                        result.Parameters.GetValue<bool>(nameof(CompositionSettingViewModel.ApplyToneMappingWhenNested)),
                        result.Parameters.GetValue<int>(nameof(CompositionSettingViewModel.ShutterAngle)),
                        result.Parameters.GetValue<int>(nameof(CompositionSettingViewModel.ShutterPhase)),
                        result.Parameters.GetValue<int>(nameof(CompositionSettingViewModel.MotionBlurSampleCount)),
                        result.Parameters.GetValue<Guid>(CompositionSettingViewModel.SelectedRendererPluginId),
                        result.Parameters.GetValue<Guid>(CompositionSettingViewModel.SelectedToneMapperPluginId),
                        result.Parameters.ContainsKey(CompositionSettingViewModel.RendererSettingViewData),
                        result.Parameters.ContainsKey(CompositionSettingViewModel.RendererSettingViewData) ? result.Parameters.GetValue<object>(CompositionSettingViewModel.RendererSettingViewData) : null,
                        result.Parameters.ContainsKey(CompositionSettingViewModel.ToneMapperSettingViewData),
                        result.Parameters.ContainsKey(CompositionSettingViewModel.ToneMapperSettingViewData) ? result.Parameters.GetValue<object>(CompositionSettingViewModel.ToneMapperSettingViewData) : null
                    );
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            OpenRenderSettingCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null)
                {
                    return;
                }

                var settingParams = new DialogParameters
                {
                    { RenderSettingViewModel.CompositionParameterName, CompositionModel },
                    { nameof(RenderSettingViewModel.RenderRangeType), RenderRangeType.Workarea },
                    { nameof(RenderSettingViewModel.BeginTime), CompositionModel.WorkareaBegin },
                    { nameof(RenderSettingViewModel.EndTime), CompositionModel.WorkareaEnd },
                    { nameof(RenderSettingViewModel.IsOutputVideo), true },
                    { nameof(RenderSettingViewModel.IsOutputAudio), true },
                    { nameof(RenderSettingViewModel.Mode), RenderSettingMode.Enqueue },
                };
                IDialogResult? settingResult = null;
                DialogService.ShowDialog(nameof(RenderSettingView), settingParams, r => settingResult = r);
                if (settingResult?.Result == ButtonResult.OK)
                {
                    CompositionModel.EnqueueRender(
                        settingResult.Parameters.GetValue<string>(nameof(RenderSettingViewModel.FilePath)),
                        settingResult.Parameters.GetValue<RenderRangeType>(nameof(RenderSettingViewModel.RenderRangeType)),
                        settingResult.Parameters.GetValue<Time>(nameof(RenderSettingViewModel.BeginTime)),
                        settingResult.Parameters.GetValue<Time>(nameof(RenderSettingViewModel.EndTime)),
                        settingResult.Parameters.GetValue<bool>(nameof(RenderSettingViewModel.IsOutputVideo)),
                        settingResult.Parameters.GetValue<bool>(nameof(RenderSettingViewModel.IsOutputAudio)),
                        settingResult.Parameters.GetValue<ExportLifetimeContext<IOutput>>(RenderSettingViewModel.OutputParameterName)
                    );
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToNextFrameCommand = new DelegateCommand(() =>
            {
                CurrentTime = (CurrentTime + FrameDuration).RoundToFrameRate(FrameRate);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToPreviousFrameCommand = new DelegateCommand(() =>
            {
                CurrentTime = (CurrentTime - FrameDuration).RoundToFrameRate(FrameRate);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToNext10FrameCommand = new DelegateCommand(() =>
            {
                CurrentTime = (CurrentTime + FrameDuration * 10.0).RoundToFrameRate(FrameRate);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToPrevious10FrameCommand = new DelegateCommand(() =>
            {
                CurrentTime = (CurrentTime - FrameDuration * 10.0).RoundToFrameRate(FrameRate);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToCompositionBeginCommand = new DelegateCommand(() =>
            {
                TimeBarRangeStart = Time.Zero;
                CurrentTime = Time.Zero;
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToCompositionEndCommand = new DelegateCommand(() =>
            {
                TimeBarRangeStart = Duration - TimeBarRange;
                CurrentTime = (Duration - FrameDuration).RoundToFrameRate(FrameRate);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveIndicatorToSelectLayerInPointCommand = new DelegateCommand(() =>
            {
                if (SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                var targetLayer = SelectedLayers[0];
                CurrentTime = (targetLayer.SourceStartPoint + targetLayer.InPoint).RoundToFrameRate(FrameRate);
                TimeBarRangeStart = Time.MaxAndMin(CurrentTime - TimeBarRange * 0.5, Time.Zero, Duration - TimeBarRange);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            MoveIndicatorToSelectLayerOutPointCommand = new DelegateCommand(() =>
            {
                if (SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                var targetLayer = SelectedLayers[0];
                CurrentTime = (targetLayer.SourceStartPoint + targetLayer.OutPoint - FrameDuration).RoundToFrameRate(FrameRate);
                TimeBarRangeStart = Time.MaxAndMin(CurrentTime - TimeBarRange * 0.5, Time.Zero, Duration - TimeBarRange);
                CurrentTimeChangeByUserPublisher.Publish(this, EventArgs.Empty);
            }, () => CompositionModel != null && (SelectedLayers?.Count ?? 0) > 0)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers!.Count);

            PlayOrStopCommand = new DelegateCommand(() => EventHubModel.NotifyPlayOrStop(), () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            PlayRateChangeCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                var baseTargetLayer = SelectedLayers[0];
                var param = new DialogParameters
                {
                    { nameof(PlayRateSettingViewModel.PlayRate), baseTargetLayer.PlayRate },
                    { nameof(PlayRateSettingViewModel.SourceDuration), baseTargetLayer.SourceDuration },
                    { nameof(PlayRateSettingViewModel.CompositionFrameRate), FrameRate }
                };
                IDialogResult? result = null;
                DialogService.ShowDialog(nameof(PlayRateSettingView), param, r => result = r);
                if (result != null && result.Result == ButtonResult.OK)
                {
                    CompositionModel.ChangeLayerPlayRate([..SelectedLayers.Select(l => l.LayerId)], result.Parameters.GetValue<double>(nameof(PlayRateSettingViewModel.PlayRate)));
                }
            }, () => CompositionModel != null && SelectedLayers != null && SelectedLayers.Count > 0 && SelectedLayers.All(l => l.HasDuration))
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers);

            ChangeLayerFreezeFrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                var baseTargetLayer = SelectedLayers[0];
                CompositionModel.ChangeFreezeFrame([..SelectedLayers.Select(l => l.LayerId)], !baseTargetLayer.IsFreezeFrame, CurrentTime);
            }, () => CompositionModel != null && SelectedLayers != null && SelectedLayers.Count > 0 && SelectedLayers.All(l => l.HasDuration))
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers);

            GenerateAudioLevelValueKeyFrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1)
                {
                    return;
                }

                IDialogResult? settingResult = null;
                DialogService.ShowDialog(nameof(GenerateAudioLevelValueKeyFrameView), r => settingResult = r);
                if (settingResult?.Result == ButtonResult.OK)
                {
                    CompositionModel.GenerateAudioLevelValueKeyFrame([.. SelectedLayers.Select(l => l.LayerId)], settingResult.Parameters.GetValue<AudioLevelValueType>(nameof(GenerateAudioLevelValueKeyFrameViewModel.Type)));
                }
            }, () => CompositionModel != null && SelectedLayers != null && SelectedLayers.Count > 0 && SelectedLayers.All(l => l.HasAudio))
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers);

            MoveWorkareaBeginToIndicatorCommand = new DelegateCommand(() =>
            {
                CompositionModel?.ChangeWorkarea(Time.MaxAndMin(CurrentTime, Time.Zero, (WorkareaEnd - FrameDuration).RoundToFrameRate(FrameRate)), WorkareaEnd);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveWorkareaEndToIndicatorCommand = new DelegateCommand(() =>
            {
                CompositionModel?.ChangeWorkarea(WorkareaBegin, Time.MaxAndMin(CurrentTime, (WorkareaBegin + FrameDuration).RoundToFrameRate(FrameRate), Duration));
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            MoveMarkerCommand = new DelegateCommand<Tuple<Marker, Time>>(t =>
            {
                if (CompositionModel == null)
                {
                    return;
                }

                CompositionModel.MoveMarker(t.Item1, t.Item2);
            }, _ => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddMarkerCommand = new DelegateCommand<Time?>(time =>
            {
                if (CompositionModel == null || !time.HasValue)
                {
                    return;
                }

                CompositionModel.AddMarker(time.Value);
            }, _ => CompositionModel != null).ObservesProperty(() => CompositionModel);

            DeleteMarkerCommand = new DelegateCommand<Marker>(marker =>
            {
                if (CompositionModel == null || !(CompositionMarkers?.Contains(marker) ?? false))
                {
                    return;
                }

                CompositionModel.DeleteMarker(marker);
            }, _ => CompositionModel != null).ObservesProperty(() => CompositionModel);

            EditMarkerNameCommand = new DelegateCommand<Marker>(marker =>
            {
                if (CompositionModel == null || !(CompositionMarkers?.Contains(marker) ?? false))
                {
                    return;
                }

                var param = new DialogParameters
                {
                    { nameof(NameSettingViewModel.Title), LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Dialog_MarkerName_Title) },
                    { nameof(NameSettingViewModel.Label), LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Dialog_MarkerName_Label) },
                    { nameof(NameSettingViewModel.Name), marker.Name },
                    { nameof(NameSettingViewModel.AllowEmptyName), true }
                };
                IDialogResult? result = null;
                DialogService.ShowDialog(nameof(NameSettingView), param, r => result = r);
                if (result != null && result.Result == ButtonResult.OK)
                {
                    var newName = result.Parameters.GetValue<string>(nameof(NameSettingViewModel.Name));
                    if (marker.Name != newName)
                    {
                        CompositionModel.ChangeMarkerName(marker, newName);
                    }
                }
            }, _ => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AddMarkerToCurrentTimeCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null)
                {
                    return;
                }

                CompositionModel.AddMarker(CurrentTime);
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            SavePresetCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedShortcutCommandTarget == null)
                {
                    return;
                }

                SelectedShortcutCommandTarget.SavePresetCommand.Execute(SelectedItemType);
            }, () => CompositionModel != null && SelectedShortcutCommandTarget != null)
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedShortcutCommandTarget);

            LoadPresetCommand = new DelegateCommand(() =>
            {
                if (SelectedShortcutCommandTarget != null)
                {
                    SelectedShortcutCommandTarget.LoadPresetCommand.Execute(SelectedItemType);
                }
                else
                {
                    if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1 && SelectedLayers.Any(l => l.EditingParameter != EditingLayerParameter.None))
                    {
                        return;
                    }

                    var open = new OpenFileDialog
                    {
                        Filter = $"{LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Dialog_OpenEffectOrMaskPreset_Filter_EffectPreset)}({Const.PropertyEffectExtensionFilter},{Const.PropertyMaskExtensionFilter})|{Const.PropertyEffectExtensionFilter};{Const.PropertyMaskExtensionFilter}"
                    };
                    if (!(open.ShowDialog() ?? false))
                    {
                        return;
                    }

                    var ids = SelectedLayers.Select(l => l.LayerId).ToArray();
                    try
                    {
                        if (Path.GetExtension(open.FileName).Contains(Const.PropertyEffectExtension))
                        {
                            CompositionModel.LoadEffectPreset(ids, open.FileName);
                        }
                        else
                        {
                            CompositionModel.LoadMaskPreset(ids, open.FileName);
                        }
                    }
                    catch
                    {
                        var title = LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Dialog_LoadPresetError_Title);
                        var text = LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Dialog_LoadPresetError_Text);
                        MessageBox.Show(text, title, MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            PrecomposeCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null || SelectedLayers == null || SelectedLayers.Count < 1 || SelectedLayers.All(l => l.IsNotRenderable))
                {
                    return;
                }

                var param = new DialogParameters
                {
                    { nameof(PrecomposeSettingViewModel.LayerName), SelectedLayers[0].Name },
                    { nameof(PrecomposeSettingViewModel.HasParent), SelectedLayers.Any(l => l.ParentLayerId.HasValue) },
                    { nameof(PrecomposeSettingViewModel.TargetIsSingleLayer), SelectedLayers.Count == 1 }
                };
                IDialogResult? result = null;
                DialogService.ShowDialog(nameof(PrecomposeSettingView), param, r => result = r);
                if (result != null && result.Result == ButtonResult.OK)
                {
                    var compositionName = result.Parameters.GetValue<string>(nameof(PrecomposeSettingViewModel.NewCompositionName));
                    var mode = result.Parameters.GetValue<PrecomposeMode>(nameof(PrecomposeSettingViewModel.Mode));
                    var alignDuration = result.Parameters.GetValue<bool>(nameof(PrecomposeSettingViewModel.AlignDurationToLayer));
                    var copyParent = result.Parameters.GetValue<bool>(nameof(PrecomposeSettingViewModel.CopyParent));

                    using var checker = CycleChecker.StartCheck();

                    CompositionModel.Precompose([..SelectedLayers.Select(l => l.LayerId)], compositionName, mode == PrecomposeMode.MoveAll, alignDuration, copyParent, LastSelectedLayerId);
                }
            }, () => CompositionModel != null && SelectedLayers != null && SelectedLayers.Count > 0 && SelectedLayers.Any(l => !l.IsNotRenderable))
                .ObservesProperty(() => CompositionModel)
                .ObservesProperty(() => SelectedLayers);

            SaveCurrentTimeFrameCommand = new DelegateCommand(() =>
            {
                if (CompositionModel == null)
                {
                    return;
                }

                var save = new SaveFileDialog
                {
                    Filter = "PNG(*.png)|*.png|JPEG(*.jpg)|*.jpg|GIF(*.gif)|*.gif|TIFF(*.tiff)|*.tiff"
                };
                if (!(save.ShowDialog() ?? false))
                {
                    return;
                }

                using var checker = CycleChecker.StartCheck();

                using var image = CompositionModel.RenderFrame(CurrentTime, 1.0F, true, ApplicationModel.UseGpu);
                var managedImage = image.ToManaged();
                var imageBuffer = ArrayPool<int>.Shared.Rent(managedImage.DataLength);
                imageBuffer.AsSpan(0, managedImage.DataLength).Clear();
                ImageConversion.ConvertToBGRA32(managedImage.Data, imageBuffer, managedImage.DataLength);
                var writableBitmap = new WriteableBitmap(managedImage.Width, managedImage.Height, 96.0, 96.0, PixelFormats.Bgra32, null);
                writableBitmap.WritePixels(new Int32Rect(0, 0, managedImage.Width, managedImage.Height), imageBuffer, managedImage.Width * 4, 0);

                using var stream = new FileStream(save.FileName, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite);
                var encoder = Path.GetExtension(save.FileName) switch
                {
                    ".bmp" => new BmpBitmapEncoder(),
                    ".jpg" => new JpegBitmapEncoder { QualityLevel = 100 },
                    ".gif" => new GifBitmapEncoder(),
                    ".tiff" => new TiffBitmapEncoder(),
                    _ => (BitmapEncoder)new PngBitmapEncoder()
                };
                encoder.Frames.Add(BitmapFrame.Create(writableBitmap));
                encoder.Save(stream);

                ArrayPool<int>.Shared.Return(imageBuffer);
                if (managedImage != image)
                {
                    managedImage.Dispose();
                }
            }, () => CompositionModel != null).ObservesProperty(() => CompositionModel);

            AudioPlayerModel = audioPlayerModel;
        }

        public bool SelectLayer(Guid? layerId, bool isMultiSelect)
        {
            if (layerId == null && !isMultiSelect)
            {
                SelectedLayers?.Clear();
                SelectedItemType = SelectItemType.None;
                SelectedTargetTree = null;
                LastSelectedObjectHashCode = 0;
            }
            else if (Layers != null && SelectedLayers != null)
            {
                if (isMultiSelect)
                {
                    var selected = SelectedLayers.FirstOrDefault(l => l.LayerId == layerId);
                    if (selected != null)
                    {
                        SelectedLayers.Remove(selected);
                    }
                    else
                    {
                        var layer = Layers.First(l => l.LayerId == layerId);
                        if (!layer.IsLock)
                        {
                            SelectedLayers.Add(layer);
                        }
                    }
                }
                else if (SelectedLayers.All(l => l.LayerId != layerId))
                {
                    SelectedLayers.Clear();
                    CurrentEditingCompositionId = CompositionModel?.CompositionId;
                    var layer = Layers.First(l => l.LayerId == layerId);
                    if (!layer.IsLock)
                    {
                        SelectedLayers.Add(layer);
                    }
                }

                if (SelectedLayers.Count > 0)
                {
                    if (SelectedItemType != SelectItemType.Layer)
                    {
                        foreach (var layer in SelectedLayers)
                        {
                            layer.DeSelect();
                        }
                        SelectedItemType = SelectItemType.Layer;
                        SelectedTargetTree = [SelectedLayers.First(l => l.LayerId == layerId)];
                        LastSelectedObjectHashCode = SelectedTargetTree[0].GetHashCode();
                    }
                }
                else
                {
                    SelectedItemType = SelectItemType.None;
                    SelectedTargetTree = null;
                    LastSelectedObjectHashCode = 0;
                }
            }

            return SelectedItemType == SelectItemType.Layer;
        }

        public SelectPreviewResult SelectByPreview(Vector2d screenPos, Vector2d previewImageScale, Time currentTime, SelectFilterType filterType)
        {
            if (CompositionModel == null || Layers == null)
            {
                return SelectPreviewResult.None;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction && SelectedTargetTree?.Last() is LayerViewModel selectedLayer)
            {
                using var checker = CycleChecker.StartCheck();
                if (interaction.HitTestInteraction(screenPos, previewImageScale, CompositionModel.GetCoordTransformer(currentTime, selectedLayer.LayerId)))
                {
                    return SelectPreviewResult.PropertyInteraction;
                }
            }

            Guid layerId;
            using (var checker = CycleChecker.StartCheck())
            {
                layerId = CompositionModel.FindLayerByPreviewPosition(CurrentTime, screenPos) ?? Guid.Empty;
            }

            if (layerId == Guid.Empty)
            {
                SelectedLayers?.Clear();
                SelectedItemType = SelectItemType.None;
                SelectedTargetTree = null;
                LastSelectedObjectHashCode = 0;

                return SelectPreviewResult.None;
            }
            var layer = Layers.First(l => l.LayerId == layerId);

            var isFilterHit = ((filterType & SelectFilterType.Image) != SelectFilterType.None && layer.HasImage && !layer.IsText) ||
                ((filterType & SelectFilterType.Text) != SelectFilterType.None && layer.IsText) ||
                ((filterType & SelectFilterType.Audio) != SelectFilterType.None && layer.HasAudio) ||
                ((filterType & SelectFilterType.Camera) != SelectFilterType.None && layer.IsCamera) ||
                ((filterType & SelectFilterType.Light) != SelectFilterType.None && layer.IsLight) ||
                ((filterType & SelectFilterType.NullObject) != SelectFilterType.None && layer.IsNullObject);
            if (!isFilterHit)
            {
                SelectedLayers?.Clear();
                SelectedItemType = SelectItemType.None;
                SelectedTargetTree = null;
                LastSelectedObjectHashCode = 0;

                return SelectPreviewResult.None;
            }

            if (SelectLayer(layer.LayerId, Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl) || Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift)))
            {
                LastSelectedLayerId = layer.LayerId;
                return SelectPreviewResult.Layer;
            }
            else
            {
                return SelectPreviewResult.None;
            }
        }

        public void DragOver(IDropInfo dropInfo)
        {
            if (Layers == null || CompositionModel == null)
            {
                return;
            }

            switch (dropInfo.Data)
            {
                case IFootageViewModel:
                case IFootageViewModel[]:
                    dropInfo.Effects = DragDropEffects.Copy;
                    if (dropInfo.TargetItem is LayerViewModel)
                    {
                        dropInfo.DropTargetAdorner = DropTargetAdorners.Insert;
                    }
                    break;
                case LayerViewModel layer when Layers.Contains(layer):
                case ItemDragData<LayerViewModel> itemDragData when itemDragData.SelectedItems.All(Layers.Contains):
                    dropInfo.Effects = DragDropEffects.Move;
                    dropInfo.DropTargetAdorner = DropTargetAdorners.Insert;
                    break;
            }
        }

        public void Drop(IDropInfo dropInfo)
        {
            if (Layers == null || CompositionModel == null)
            {
                return;
            }

            switch (dropInfo.Data)
            {
                case IFootageViewModel footage:
                    CompositionModel.InsertLayers(footage.FootageId, dropInfo.InsertIndex);
                    break;
                case IFootageViewModel[] footages:
                    CompositionModel.InsertLayers([..footages.Select(f => f.FootageId)], dropInfo.InsertIndex);
                    break;
                case LayerViewModel layer:
                    {
                        var newIndex = dropInfo.InsertIndex;
                        if (Layers.IndexOf(layer) < newIndex)
                        {
                            newIndex--;
                        }
                        CompositionModel.MoveLayer(layer.LayerId, newIndex);
                    }
                    break;
                case ItemDragData<LayerViewModel> itemDragData:
                    {
                        var newIndex = dropInfo.InsertIndex;
                        if (Layers.IndexOf(itemDragData.DragItem) < newIndex)
                        {
                            newIndex--;
                        }
                        CompositionModel.MoveLayers([..itemDragData.SelectedItems.Select(l => l.LayerId)], itemDragData.DragItem.LayerId, newIndex);
                    }
                    break;
            }
        }

        int GetFirstSelectedLayerIndex()
        {
            if (Layers != null && SelectedLayers != null && SelectedLayers.Count > 0)
            {
                var firstSelectedId = SelectedLayers[0].LayerId;
                return Layers.FindIndex(l => l.LayerId == firstSelectedId);
            }
            else
            {
                return 0;
            }
        }

        partial void WiringModel();

        partial void BindComposition();

        partial void UnbindComposition();

        private void EventHubModel_AbortEditDurationRequest(object? sender, AbortEditDurationEventArgs e)
        {
            if (!IsEditingDuration || CompositionModel == null || Layers == null || e.CompositionId != CompositionId || DurationManipulation == null)
            {
                return;
            }

            DurationManipulation.Abort();
            IsEditingDuration = false;
            DurationManipulation = null;
        }

        private void EventHubModel_UpdateDurationRequest(object? sender, UpdateDurationEventArgs e)
        {
            if (!IsEditingDuration || CompositionModel == null || Layers == null || e.CompositionId != CompositionId || DurationManipulation == null)
            {
                return;
            }

            if (e.IsCommit)
            {
                DurationManipulation.Commit(e.InPointDiff, e.OutPointDiff, e.SourceStartPointDiff);
                IsEditingDuration = false;
                DurationManipulation = null;
            }
            else
            {
                DurationManipulation.Update(e.InPointDiff, e.OutPointDiff, e.SourceStartPointDiff);
            }
        }

        private void EventHubModel_BeginEditDurationRequest(object? sender, BeginEditDurationEventArgs e)
        {
            if (IsEditingAny || CompositionModel == null || Layers == null || e.CompositionId != CompositionId || Layers.All(l => l.LayerId != e.LayerId))
            {
                return;
            }

            var targetLayers = (SelectedLayers?.Any(l => l.LayerId == e.LayerId) ?? false) ? SelectedLayers.ToArray() : [Layers.First(l => l.LayerId == e.LayerId)];
            switch (e.Type)
            {
                case BeginEditDurationEventArgs.DurationType.InPoint:
                    DurationManipulation = new InPointDurationManipulationState(CompositionModel, targetLayers, HistoryModel);
                    break;
                case BeginEditDurationEventArgs.DurationType.OutPoint:
                    DurationManipulation = new OutPointDurationManipulationState(CompositionModel, targetLayers, HistoryModel);
                    break;
                case BeginEditDurationEventArgs.DurationType.SourceStartPoint:
                    DurationManipulation = new SourceStartPointDurationManipulationState(CompositionModel, targetLayers, HistoryModel);
                    break;
                case BeginEditDurationEventArgs.DurationType.Slip:
                    DurationManipulation = new SlipDurationManipulationState(CompositionModel, targetLayers, HistoryModel);
                    break;
            }

            IsEditingDuration = DurationManipulation != null;
        }

        private void EventHubModel_AddEffectToSelectedLayers(object? sender, AddEffectEventArgs e)
        {
            if (IsEditingAny || CompositionModel == null || Layers == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (e.TargetLayerId.HasValue)
            {
                if (Layers.All(l => l.LayerId != e.TargetLayerId))
                {
                    return;
                }

                if ((SelectedLayers != null && SelectedLayers.Any(l => l.LayerId == e.TargetLayerId)))
                {
                    CompositionModel.AddEffectsToLayers([..SelectedLayers.Select(l => l.LayerId)], e.EffectPluginIds);
                }
                else
                {
                    CompositionModel.AddEffectsToLayers([e.TargetLayerId.Value], e.EffectPluginIds);
                }
            }
            else if (SelectedLayers != null && SelectedLayers.Count > 0)
            {
                CompositionModel.AddEffectsToLayers([.. SelectedLayers.Select(l => l.LayerId)], e.EffectPluginIds);
            }
        }

        private void EventHubModel_KeyDownWhenUsingTool(object? sender, InteractionKeyEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction)
            {
                using var checker = CycleChecker.StartCheck();
                e.Processed = interaction.KeyDown(e.Key, e.ScreenPos, e.PreviewImageScale, CompositionModel.GetCoordTransformer(e.CurrentTime, interaction.ParentLayerId));
            }
        }

        private void EventHubModel_KeyUpWhenUsingTool(object? sender, InteractionKeyEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction)
            {
                using var checker = CycleChecker.StartCheck();
                e.Processed = interaction.KeyUp(e.Key, e.ScreenPos, e.PreviewImageScale, CompositionModel.GetCoordTransformer(e.CurrentTime, interaction.ParentLayerId));
            }
        }

        private void EventHubModel_AbortUseToolRequest(object? sender, AbortUseToolEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction && interaction.IsInteracting)
            {
                interaction.AbortInteraction();
                return;
            }
            else if (!IsUsingTool || PreviewManipulation == null)
            {
                return;
            }

            PreviewManipulation.Abort();
            IsUsingTool = false;
            PreviewManipulation = null;
        }

        private void EventHubModel_MoveLayersByToolRequest(object? sender, MoveLayersByToolEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction && interaction.IsInteracting)
            {
                using var checker = CycleChecker.StartCheck();
                if (e.IsCommit)
                {
                    interaction.MouseLeftButtonUp(e.NextScreenPos, e.PreviewImageScale, CompositionModel.GetCoordTransformer(e.CurrentTime, interaction.ParentLayerId));
                }
                else
                {
                    interaction.MouseLeftButtonDrag(e.NextScreenPos, e.PreviewImageScale, CompositionModel.GetCoordTransformer(e.CurrentTime, interaction.ParentLayerId));
                }
                return;
            }
            if (!IsUsingTool || PreviewManipulation is not PreviewMouseManipulationStateBase mouseManipulation)
            {
                return;
            }

            if (e.IsCommit)
            {
                mouseManipulation.Commit(e.NextScreenPos);
                IsUsingTool = false;
                PreviewManipulation = null;
            }
            else
            {
                mouseManipulation.Update(e.NextScreenPos);
            }
        }

        private void EventHubModel_BeginUseToolRequest(object? sender, BeginUseToolEventArgs e)
        {
            if (IsEditingAny || CompositionModel == null || Layers == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction)
            {
                using var checker = CycleChecker.StartCheck();
                if (interaction.MouseLeftButtonDown(e.StartScreenPosition, e.PreviewImageScale, CompositionModel.GetCoordTransformer(e.CurrentTime, interaction.ParentLayerId)))
                {
                    return;
                }
            }

            if ((SelectedItemType != SelectItemType.Layer && e.Type.HasFlag(BeginUseToolEventArgs.PropertyType.LayerProperty)))
            {
                return;
            }

            Guid? activeCameraId;
            CameraSetting? cameraSetting;
            Guid? baseLayerId;
            LayerSkeleton? baseLayerSkeleton;
            LayerSkeleton? parentLayerSkeleton;
            using (var checker = CycleChecker.StartCheck())
            {
                activeCameraId = CompositionModel.GetActiveCamera(CurrentTime)?.LayerId;
                cameraSetting = CompositionModel.GetActiveCameraSetting(CurrentTime);
                baseLayerId = CompositionModel.FindLayerByPreviewPosition(CurrentTime, e.StartScreenPosition);
                if (baseLayerId.HasValue)
                {
                    baseLayerSkeleton = CompositionModel.GetLayerSkeleton(baseLayerId.Value, CurrentTime);
                    parentLayerSkeleton = CompositionModel.GetParentLayerSkeleton(baseLayerId.Value, CurrentTime);
                }
                else
                {
                    baseLayerSkeleton = null;
                    parentLayerSkeleton = null;
                }
            }
            var baseLayerIs3D = baseLayerSkeleton?.IsEnable3D ?? false;
            var imageLayers = SelectedLayers?.Where(l => l.HasImage)?.ToArray() ?? [];

            switch (e.Type)
            {
                case BeginUseToolEventArgs.PropertyType.Transform when imageLayers.Length > 0 && baseLayerSkeleton != null:
                    PreviewManipulation = new PositionPreviewManipulationState(imageLayers, parentLayerSkeleton, CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    break;
                case BeginUseToolEventArgs.PropertyType.RotateAll when imageLayers.Length > 0 && !baseLayerIs3D && baseLayerSkeleton != null:
                case BeginUseToolEventArgs.PropertyType.RotateX when imageLayers.Length > 0 &&!baseLayerIs3D && baseLayerSkeleton != null:
                case BeginUseToolEventArgs.PropertyType.RotateY when imageLayers.Length > 0 && !baseLayerIs3D && baseLayerSkeleton != null:
                case BeginUseToolEventArgs.PropertyType.RotateZ when imageLayers.Length > 0 && baseLayerSkeleton != null:
                    PreviewManipulation = new RotateZPreviewManipulationState(imageLayers, baseLayerSkeleton, CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    break;
                case BeginUseToolEventArgs.PropertyType.RotateAll when baseLayerSkeleton != null:
                    imageLayers = [..imageLayers.Where(l => l.IsEnable3D)];
                    if (imageLayers.Length > 0)
                    {
                        PreviewManipulation = new RotateAllPreviewManipulationState(imageLayers, CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    }
                    break;
                case BeginUseToolEventArgs.PropertyType.RotateX:
                    imageLayers = [.. imageLayers.Where(l => l.IsEnable3D)];
                    if (imageLayers.Length > 0)
                    {
                        PreviewManipulation = new RotateXPreviewManipulationState(imageLayers, CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    }
                    break;
                case BeginUseToolEventArgs.PropertyType.RotateY:
                    imageLayers = [.. imageLayers.Where(l => l.IsEnable3D)];
                    if (imageLayers.Length > 0)
                    {
                        PreviewManipulation = new RotateYPreviewManipulationState(imageLayers, CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    }
                    break;
                case BeginUseToolEventArgs.PropertyType.Scale when imageLayers.Length > 0 && baseLayerSkeleton != null:
                    PreviewManipulation = new ScalePreviewManipulationState(imageLayers, baseLayerSkeleton, CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    break;
                case BeginUseToolEventArgs.PropertyType.CameraOrbit when activeCameraId != null:
                    PreviewManipulation = new CameraOrbitPreviewManipulationState(Layers.First(l => l.LayerId == activeCameraId), CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    break;
                case BeginUseToolEventArgs.PropertyType.CameraPan when activeCameraId != null:
                    PreviewManipulation = new CameraPanPreviewManipulationState(Layers.First(l => l.LayerId == activeCameraId), CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    break;
                case BeginUseToolEventArgs.PropertyType.CameraDolly when activeCameraId != null:
                    PreviewManipulation = new CameraDollyPreviewManipulationState(Layers.First(l => l.LayerId == activeCameraId), CurrentTime, CompositionModel, cameraSetting, e.StartScreenPosition, HistoryModel);
                    break;
            }

            IsUsingTool = PreviewManipulation != null;
        }

        private void EventHubModel_TextDefaultStyleChangeRequest(object? sender, TextDefaultStyleChangeEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId || SelectedLayers == null)
            {
                return;
            }

            var selectedTextLayerIds = SelectedLayers.Where(l => l.IsText).Select(l => l.LayerId).ToArray();
            if (selectedTextLayerIds.Length < 1 || !IsUsingTool)
            {
                CompositionModel.ChangeTextDefaultStyle(selectedTextLayerIds, e.TargetLayerId, e.TargetValueName, e.TargetLayerPrevValue);
            }
        }

        private void EventHubModel_RenderPreviewInteractionRequest(object? sender, RenderPreviewInteractionEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId)
            {
                return;
            }

            if (SelectedPreviewInteractionTarget is IPreviewInteractionTarget interaction && interaction.IsAlive())
            {
                var tagColor = SelectedTargetTree?.OfType<LayerViewModel>()?.FirstOrDefault()?.TagColor ?? System.Windows.Media.Colors.Red;
                using var checker = CycleChecker.StartCheck();
                interaction.Render(e.DrawingContext, e.PreviewImagePosition, e.PreviewImageScale, e.CurrentTime, FrameRate, ApplicationSetting.Setting.DisplayFrameRangePropertyInPreview, tagColor, CompositionModel.GetCoordTransformer(e.CurrentTime, interaction.ParentLayerId));
                return;
            }

            if (SelectedLayers?.FirstOrDefault(l => l.LayerId == LastSelectedLayerId) is LayerViewModel selectedLayer)
            {
                using var checker = CycleChecker.StartCheck();
                LayerTranslateVisualizer.Render(e.DrawingContext, e.PreviewImagePosition, e.PreviewImageScale, selectedLayer, e.CurrentTime, FrameRate, selectedLayer.TagColor, CompositionModel.GetCoordTransformer(e.CurrentTime, selectedLayer.LayerId));
            }
        }

        private void EventHubModel_BeginTextEdit(object? sender, TextEditEventArgs e)
        {
            if (IsEditingAny || CompositionModel == null || e.CompositionId != CompositionId || Layers?.FirstOrDefault(l => l.LayerId == e.TargetLayerId) is not LayerViewModel layer || !layer.IsText)
            {
                return;
            }

            PreviewManipulation = new TextLayerPreviewManipulationState(CurrentTime, CompositionModel, HistoryModel, layer);
            IsUsingTool = true;
        }

        private void EventHubModel_EndTextEdit(object? sender, TextEditEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId)
            {
                return;
            }
            if (!IsUsingTool || PreviewManipulation is not TextLayerPreviewManipulationState textLayerManipulation)
            {
                return;
            }

            textLayerManipulation.Commit();
            PreviewManipulation = null;
            IsUsingTool = false;
        }

        private void EventHubModel_TextEditing(object? sender, TextEditingEventArgs e)
        {
            if (CompositionModel == null || e.CompositionId != CompositionId || Layers?.FirstOrDefault(l => l.LayerId == e.TargetLayerId) is not LayerViewModel layer || !layer.IsText)
            {
                return;
            }
            if (!IsUsingTool || PreviewManipulation is not TextLayerPreviewManipulationState textLayerManipulation)
            {
                return;
            }

            textLayerManipulation.UpdateText(e.Offset, e.RemovedText, e.InsertedText);
        }

        private void HistoryModel_HistoryChanged(object? sender, EventArgs e)
        {
            if (!IsUsingTool || PreviewManipulation == null)
            {
                return;
            }

            PreviewManipulation.Abort();
            IsUsingTool = false;
            PreviewManipulation = null;
        }

        private void TimelineViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(CompositionModel):
                    if (CompositionModel == null)
                    {
                        Title = LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Timeline_EmptyTitle);
                        Duration = Time.Zero;
                        FrameRate = 30.0;
                        FrameDuration = new Time(1, 30.0);
                    }
                    else
                    {
                        Title = CompositionModel.Name;
                    }
                    SelectedItemType = SelectItemType.None;
                    break;
                case nameof(Name):
                    if (CompositionModel == null)
                    {
                        Title = LanguageResourceDictionary.Dictionary.GetText(LanguageResourceDictionary.Timeline_EmptyTitle);
                    }
                    else
                    {
                        Title = Name;
                    }
                    break;
                case nameof(Duration):
                case nameof(TimeBarRange):
                    TimelineScrollBarMax = Duration - TimeBarRange;
                    break;
                case nameof(CurrentEditingCompositionId) when CurrentEditingCompositionId == CompositionModel?.CompositionId && SelectedLayers != null:
                    SelectedLayerIdsForPreview = new ObservableCollection<Guid>(SelectedLayers.Select(l => l.LayerId));
                    break;
                case nameof(IsScrubbing) when CompositionModel != null:
                    if (IsScrubbing)
                    {
                        AudioPlayerModel.PlayScrub();
                    }
                    else
                    {
                        AudioPlayerModel.StopScrub();
                    }
                    break;
                case nameof(CurrentTime) when CompositionModel != null && IsScrubbing && Keyboard.IsKeyDown(Key.LeftCtrl):
                    AudioPlayerModel.AddScrubSample(CompositionModel.RenderAudio(CurrentTime, CompositionModel.FrameDuration));
                    break;
            }
        }

        private void TimelineViewModel_PaneSelected(object? sender, EventArgs e)
        {
            CurrentEditingCompositionId = CompositionModel?.CompositionId;
        }

        private void CompositionModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CompositionModel.IsEnableShy) && (CompositionModel?.IsEnableShy ?? true))
            {
                foreach (var l in (SelectedLayers?.Where(l => l.IsEnableShy)?.ToArray() ?? []))
                {
                    l.DeSelect();
                    SelectedLayers?.Remove(l);
                }
            }
        }

        private void Layers_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            foreach (var layer in e.OldItems?.OfType<LayerViewModel>() ?? [])
            {
                SelectedLayers?.Remove(layer);
            }
            if (Layers?.All(l => l.LayerId != LastSelectedLayerId) ?? false)
            {
                LastSelectedLayerId = null;
            }
        }

        private void SelectedLayers_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                if (Layers != null)
                {
                    foreach (var vm in Layers)
                    {
                        vm.DeSelect();
                    }
                }
                SelectedLayerIdsForPreview?.Clear();
                SelectedItemType = SelectItemType.None;
                SelectedPreviewInteractionTarget?.AbortInteraction();
                SelectedTargetTree = null;
                LastSelectedObjectHashCode = 0;
            }
            else
            {
                if (e.OldItems != null)
                {
                    foreach (var vm in e.OldItems.OfType<LayerViewModel>())
                    {
                        vm.DeSelect();
                        SelectedLayerIdsForPreview?.Remove(vm.LayerId);
                    }
                    if (CurrentEditingCompositionId == CompositionModel?.CompositionId)
                    {
                        foreach (var vm in e.OldItems.OfType<LayerViewModel>())
                        {
                            if (SelectedLayerIdsForPreview?.Contains(vm.LayerId) ?? false)
                            {
                                SelectedLayerIdsForPreview?.Remove(vm.LayerId);
                            }
                        }
                    }
                }
                if (e.NewItems != null)
                {
                    if (CurrentEditingCompositionId == CompositionModel?.CompositionId)
                    {
                        foreach (var vm in e.NewItems.OfType<LayerViewModel>())
                        {
                            if (!(SelectedLayerIdsForPreview?.Contains(vm.LayerId) ?? true))
                            {
                                SelectedLayerIdsForPreview?.Add(vm.LayerId);
                            }
                        }
                    }
                }
            }
        }

        private void LayerViewModel_LayerSwitchChangeRequest(object? sender, LayerSwitchEventArgs e)
        {
            if (sender is not LayerViewModel layerViewModel || CompositionModel == null || SelectedLayers == null || !(Layers?.Contains(layerViewModel) ?? false))
            {
                return;
            }

            var targetLayers = new List<LayerViewModel>();
            if (SelectedLayers.Count == 0 || !SelectedLayers.Contains(layerViewModel))
            {
                targetLayers.Add(layerViewModel);
            }
            else
            {
                targetLayers.AddRange(SelectedLayers);
            }

            CompositionModel.ChangeLayerSwitches(targetLayers.Select(l => l.LayerId).ToArray(), e.SwitchName, e.Value);
        }

        private void LayerViewModel_BlendModeChangeRequest(object? sender, EnumEventArgs<BlendMode> e)
        {
            if (sender is not LayerViewModel layerViewModel || CompositionModel == null || SelectedLayers ==  null || !(Layers?.Contains(layerViewModel) ?? false))
            {
                return;
            }

            var targetLayers = new List<LayerViewModel>();
            if (SelectedLayers.Count == 0 || !SelectedLayers.Contains(layerViewModel))
            {
                targetLayers.Add(layerViewModel);
            }
            else
            {
                targetLayers.AddRange(SelectedLayers);
            }

            CompositionModel.ChangeBlendModes(targetLayers.Select(l => l.LayerId).ToArray(), e.NewValue);
        }

        private void LayerViewModel_TrackMatteLayerChangeRequest(object? sender, ReferenceLayerChangeEventArgs e)
        {
            if (sender is not LayerViewModel layerViewModel || CompositionModel == null || SelectedLayers == null || !(Layers?.Contains(layerViewModel) ?? false))
            {
                return;
            }

            var targetLayers = new List<LayerViewModel>();
            if (SelectedLayers.Count == 0 || !SelectedLayers.Contains(layerViewModel))
            {
                targetLayers.Add(layerViewModel);
            }
            else
            {
                targetLayers.AddRange(SelectedLayers);
            }

            CompositionModel.ChangeTrackMatteLayers(targetLayers.Select(l => l.LayerId).ToArray(), e.LayerId);
        }

        private void ViewModel_TrackMatteModeChangeRequest(object? sender, EnumEventArgs<TrackMatteMode> e)
        {
            if (sender is not LayerViewModel layerViewModel || CompositionModel == null || SelectedLayers == null || !(Layers?.Contains(layerViewModel) ?? false))
            {
                return;
            }

            var targetLayers = new List<LayerViewModel>();
            if (SelectedLayers.Count == 0 || !SelectedLayers.Contains(layerViewModel))
            {
                targetLayers.Add(layerViewModel);
            }
            else
            {
                targetLayers.AddRange(SelectedLayers);
            }

            CompositionModel.ChangeTrackMatteModes(targetLayers.Select(l => l.LayerId).ToArray(), e.NewValue);
        }

        private void ViewModel_ParentLayerChangeRequest(object? sender, ParentLayerChangeEventArgs e)
        {
            if (sender is not LayerViewModel layerViewModel || CompositionModel == null || SelectedLayers == null || !(Layers?.Contains(layerViewModel) ?? false))
            {
                return;
            }

            var targetLayers = new List<LayerViewModel>();
            if (SelectedLayers.Count == 0 || !SelectedLayers.Contains(layerViewModel))
            {
                targetLayers.Add(layerViewModel);
            }
            else
            {
                targetLayers.AddRange(SelectedLayers);
            }

            using var checker = CycleChecker.StartCheck();
            CompositionModel.ChangeParentLayer(targetLayers.Select(l => l.LayerId).ToArray(), e.LayerId, CurrentTime, e.ResetTransform, e.SkipKeepTransform);
        }

        private void ViewModel_CheckCycledParentLayerRequest(object? sender, CycledLayerEventArgs e)
        {
            if (sender is not LayerViewModel layerViewModel || CompositionModel == null || !(Layers?.Contains(layerViewModel) ?? false))
            {
                return;
            }

            e.Cycled = CompositionModel.CheckCycledParentLayer(layerViewModel.LayerId, e.LayerId);
        }

        private void ViewModel_SelectItemChanged(object? sender, SelectItemEventArgs e)
        {
            if (e.IsUserAction)
            {
                if (SelectedPreviewInteractionTarget?.IsInteracting ?? false)
                {
                    SelectedPreviewInteractionTarget.AbortInteraction();
                }
                SelectedItemType = e.SelectItemType;
                SelectedTargetTree = e.ObjectHierarchy;
                LastSelectedObjectHashCode = e.ObjectHierarchy[0].GetHashCode();
                if (e.SelectItemType == SelectItemType.Layer && SelectedLayers != null)
                {
                    foreach (var layer in SelectedLayers)
                    {
                        layer.DeSelect();
                    }
                }
            }
            if (e.SelectItemType != SelectItemType.Layer && SelectedLayers != null)
            {
                foreach (var layer in SelectedLayers.Where(v => v != e.Layer).ToArray())
                {
                    layer.DeSelect();
                    SelectedLayers.Remove(layer);
                }
                if (e.Layer != null && !e.Layer.IsLock && !SelectedLayers.Contains(e.Layer))
                {
                    SelectedLayers.Add(e.Layer);
                }
            }
            if (SelectedShortcutCommandTarget != null || (e.SelectItemType == SelectItemType.Layer && e.Layer != null && (SelectedLayers?.Contains(e.Layer) ?? false)))
            {
                CurrentEditingCompositionId = CompositionModel?.CompositionId;
                LastSelectedLayerId = e.Layer?.LayerId;
            }
            else
            {
                LastSelectedLayerId = null;
                SelectedTargetTree = null;
                LastSelectedObjectHashCode = 0;
                if ((SelectedLayers?.Count ?? 0) < 1)
                {
                    SelectedItemType = SelectItemType.None;
                }
            }
        }
    }

    enum SelectItemType
    {
        None,
        Layer,
        Effect,
        Mask,
        Property,
        PropertyGroup,
        KeyFrame,
    }

    enum SelectPreviewResult
    {
        None,
        Layer,
        PropertyInteraction
    }

    public enum SelectFilterType
    {
        None = 0,
        Image = 0b000_0_01,
        Text = 0b000_0_10,
        Audio = 0b000_1_00,
        Camera = 0b001_0_00,
        Light = 0b010_0_00,
        NullObject = 0b100_0_00,
        AllImage = Image | Text,
        Special = Camera | Light | NullObject,
        All = AllImage | Audio | Special,
    }
}
