using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.Core.Model;
using uWED.Runtime.UI.EventBus;
using uWED.Runtime.UI.Inspector;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.Textures;
using Vertex = uWED.Runtime.Core.Map.Model.Vertex;

namespace uWED.Runtime.UI.Binder
{
    public class InspectorBinder
    {
        private InfoPanel m_infoPanel;
        private MeshPreviewPanel m_meshPreviewPanel;
        private StatisticsPanel m_statistics;
        private EditorStatus.Mode m_mode;
        private EditorStatus.Construct m_construct;
        private Vector2 m_mousePos;
        private CursorInfo m_lastCursorInfo;
        private ITextureInfoProvider m_subscribedProvider;

        public InspectorBinder(VisualElement parent, InfoPanel infoPanel, MeshPreviewPanel meshPreviewPanel, StatisticsPanel statistics)
        {
            m_infoPanel = infoPanel;
            m_meshPreviewPanel = meshPreviewPanel;
            m_statistics = statistics;
            m_mode = EditorStatus.Mode.Objects;
            m_construct = EditorStatus.Construct.Idle;
            m_mousePos = Vector2.zero;

            EditorEventBus.Instance.ModeChanged.Subscribe(OnEditorModeChanged);
            EditorEventBus.Instance.CursorInfoChanged.Subscribe(OnCursorInfoChanged);
            EditorEventBus.Instance.RegionMeshChanged.Subscribe(OnRegionMeshChanged);
            EditorEventBus.Instance.ConstructionModeChanged.Subscribe(OnConstructionModeChanged);
            EditorEventBus.Instance.MouseMoved.Subscribe(OnMouseMoved);

            //SetupMeshPreviewPanel(m_meshPreviewPanel);
            m_infoPanel.ClearAll();
        }

        private void SetupMeshPreviewPanel(MeshPreviewPanel panel)
        {
            panel.parent.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.button == 0 && evt.ctrlKey && m_mode == EditorStatus.Mode.Regions)
                {
                    panel.BeginOrbit(evt.mousePosition);
                    panel.parent.CaptureMouse(); // keep receiving move events past window edges
                    evt.StopPropagation();
                }
            }, TrickleDown.TrickleDown);

            panel.parent.RegisterCallback<MouseMoveEvent>(evt =>
            {
                if (!panel.IsOrbiting)
                    return;

                if (!evt.ctrlKey)
                {
                    panel.EndOrbit();
                    panel.parent.ReleaseMouse();
                    return;
                }

                panel.UpdateOrbit(evt.mousePosition);
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);

            panel.parent.RegisterCallback<MouseUpEvent>(evt =>
            {
                if (!panel.IsOrbiting)
                    return;

                panel.EndOrbit();
                panel.parent.ReleaseMouse();
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
        }
    
        private void OnEditorModeChanged(EditorStatus.Mode mode)
        {
            if (m_mode != mode)
            {
                m_mode = mode;
                m_infoPanel.ClearAll();
                m_meshPreviewPanel.Clear();
            }
        }

        // The provider is registered by the format layer, possibly after this binder exists, so it is looked
        // up on use and followed if it changes.
        private ITextureInfoProvider TextureProvider
        {
            get
            {
                if (!ServiceLocator.TryGet<ITextureInfoProvider>(out var provider))
                    provider = NullTextureInfoProvider.Instance;

                if (!ReferenceEquals(provider, m_subscribedProvider))
                {
                    if (m_subscribedProvider != null)
                        m_subscribedProvider.TexturesChanged -= OnTexturesChanged;
                    m_subscribedProvider = provider;
                    m_subscribedProvider.TexturesChanged += OnTexturesChanged;
                }
                return provider;
            }
        }

        private void OnTexturesChanged()
        {
            if (m_lastCursorInfo != null)
                OnCursorInfoChanged(m_lastCursorInfo);
        }

        private void OnCursorInfoChanged(CursorInfo ci)
        {
            m_lastCursorInfo = ci;
            InfoPanelStats ips = new InfoPanelStats()
            {
                TotalObjects = ci.Objects,
                TotalVertices = ci.Vertices,
                TotalSegments = ci.Segments,
                TotalRegions = ci.Regions,
                TotalWays = ci.Ways
            };
            m_statistics.SetStats(ips);

            //don't show panels during construction mode
            if (m_construct == EditorStatus.Construct.Constructing)
            {
                m_infoPanel.ClearAll();
                return;
            }
        
            switch (m_mode)
            {
                case EditorStatus.Mode.Objects:
                    SetObject(ci.HoverObject, ci.SelectedObjects); 
                    break;
            
                case  EditorStatus.Mode.Segments:
                    if (ci.HoverVertex != null)
                        SetVertex(ci.HoverVertex, ci.SelectedVertices, ci.SelectedSegments);
                    else
                        SetSegment(ci.HoverSegment, ci.SelectedVertices, ci.SelectedSegments);
                    break;
            
                case EditorStatus.Mode.Regions:
                    SetRegion(ci.HoverRegion, ci.SelectedRegions, ci.HoverRegionSegments, ci.SelectedRegionSegments); 
                    break;
            
                case EditorStatus.Mode.Ways:
                    SetWay(ci.HoverVertex, ci.HoverWay, null);
                    break;
            
                default:
                    m_infoPanel.ClearAll();
                    break;
            }
        }

        private void OnRegionMeshChanged(Mesh mesh)
        {
            if (mesh != null)
                m_meshPreviewPanel.Set(mesh/*, m_material*/);
            else
                m_meshPreviewPanel.Clear();
        }
    
        private void OnConstructionModeChanged(EditorStatus.Construct mode)
        {
            m_construct = mode;
            m_statistics.SetExtra(m_mousePos.x, m_mousePos.y, m_construct.ToString());
        }

        private void OnMouseMoved(Vector2 mousePos)
        {
            m_mousePos = mousePos;
            m_statistics.SetExtra(m_mousePos.x, m_mousePos.y, m_construct.ToString());
        }
    
        private static T First<T>(List<T> list) where T : class => list != null && list.Count > 0 ? list[0] : null;

        private void SetObject(MapObject active, List<MapObject> selected)
        {
            var provider = TextureProvider;
            m_infoPanel.SetHover(active, provider.GetObjectTexture(active));
            m_infoPanel.SetSelection(selected, provider.GetObjectTexture(First(selected)));
        }
    
        private void SetVertex(Vertex active, List<Vertex> selectedv, List<Segment> selecteds)
        {
            m_infoPanel.SetHover(active);
            m_infoPanel.SetSelection(selectedv, selecteds, TextureProvider.GetSegmentTextures(First(selecteds)));
        }
    
        private void SetSegment(Segment active, List<Vertex> selectedv, List<Segment> selecteds)
        {
            var provider = TextureProvider;
            m_infoPanel.SetHover(active, provider.GetSegmentTextures(active));

            // selected segments always comes with its vertices. Special case single selected segment
            List<Vertex> verts;
            if (selecteds.Count == 1)
                verts = selectedv.Where(v => v != selecteds[0].Vertex1 && v != selecteds[0].Vertex2).ToList();
            else
                verts = selectedv;

            m_infoPanel.SetSelection(verts, selecteds, provider.GetSegmentTextures(First(selecteds)));
        }
    
        private void SetRegion(Region active, List<Region> selected, int hoverSegments, int selectedSegments)
        {
            var provider = TextureProvider;
            m_infoPanel.SetHover(active, hoverSegments, provider.GetRegionTextures(active));
            m_infoPanel.SetSelection(selected, selectedSegments, provider.GetRegionTextures(First(selected)));
        }
    
        private void SetWay(Vertex activeVertex, Way active, List<Way> selected)
        {
            m_infoPanel.SetHover(active, activeVertex);
        }
    
    }
}
