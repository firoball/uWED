using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using uWED.Runtime.Core.Map.Container;
using uWED.Runtime.Core.Map.IO;
using uWED.Runtime.Core.Map.Model;
using uWED.Runtime.Core.Model;
using uWED.Runtime.Core.Modes;
using uWED.Runtime.Platform;
using uWED.Runtime.UI.EventBus;

namespace uWED.Runtime.UI.View2D
{
    public class EditorManipulator : MouseManipulator, uWED.Runtime.UI.Manipulator.IMapUsageProvider
    {
        private MapData m_mapData; //TODO: move to EditorView?
        private EditorStatus.Construct m_constructMode;
        private EditorStatus.Mode m_mode;
        private List<BaseEditorMode> m_editorModes;

        public EditorManipulator()
        {
            m_mapData = new MapData();
            m_mode = EditorStatus.Mode.Segments;
            m_constructMode = EditorStatus.Construct.Idle;

            m_editorModes = new List<BaseEditorMode>
            {
                new ObjectMode(m_mapData),
                new SegmentMode(m_mapData),
                new RegionMode(m_mapData),
                new WayMode(m_mapData)
            };

            m_mapData.Changed += OnMapDataChanged;
            EditorEventBus.Instance.ItemEdited.Subscribe(OnItemEdited);
            EditorEventBus.Instance.LoadMap.Subscribe(OnLoadMap);
            EditorEventBus.Instance.WriteMap.Subscribe(OnWriteMap);
            EditorEventBus.Instance.LoadPrefs.Subscribe(OnLoadPrefs);
            EditorEventBus.Instance.SavePrefs.Subscribe(OnSavePrefs);
        }

        protected override void RegisterCallbacksOnTarget()
        {
            m_editorModes[(int)m_mode].Drawer.SetEnabled(true);

            //add all editor mode drawers as children
            foreach (BaseEditorMode em in m_editorModes)
            {
                if (em.Drawer != null)
                    target.Add(em.Drawer);
            }

            target.RegisterCallback<MouseDownEvent>(OnMouseDown);
            target.RegisterCallback<MouseMoveEvent>(OnMouseMove);
            target.RegisterCallback<MouseCaptureOutEvent>(OnMouseOut);
            target.RegisterCallback<MouseUpEvent>(OnMouseUp);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<MouseDownEvent>(OnMouseDown);
            target.UnregisterCallback<MouseUpEvent>(OnMouseUp);
            target.UnregisterCallback<MouseMoveEvent>(OnMouseMove);
            target.UnregisterCallback<MouseCaptureOutEvent>(OnMouseOut);
        }

        private void OnMouseOut(MouseCaptureOutEvent evt)
        {

        }

        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (target is EditorView editorView)
            {
                Vector2 snappedPos = editorView.SnapWorldPos(editorView.ScreenToWorldSpace(evt.localMousePosition));
                EditorEventBus.Instance.MouseMoved.Raise(snappedPos);
            }

            m_editorModes[(int)m_mode].Drawer.SetLocalMousePosition(evt.localMousePosition);

            EditorStatus.Construct lastconstructMode = m_constructMode;
            if (m_constructMode == EditorStatus.Construct.Idle)
            {
                //middle mouse button pressed
                if ((evt.pressedButtons & 4) != 0) //Content Dragger is active
                {
                    m_constructMode = EditorStatus.Construct.Moving;
                }
                //if left mouse is pressed 
                else if ((evt.pressedButtons & 1) != 0)
                {
                    if (m_editorModes[(int)m_mode].StartDrag(evt.ctrlKey))
                    {
                        m_constructMode = EditorStatus.Construct.Dragging;
                    }
                    else
                    {
                        if (!evt.ctrlKey) // ctrl key allows multi select
                            m_editorModes[(int)m_mode].ClearSelection();
                        m_editorModes[(int)m_mode].StartSelection();
                        m_constructMode = EditorStatus.Construct.Selecting;
                    }

                }
                else
                {
                    //do nothing
                }
            }

            if (m_constructMode != lastconstructMode)
            {
                EditorEventBus.Instance.ConstructionModeChanged.Raise(m_constructMode);
            }
        }

        private void OnMouseUp(MouseUpEvent evt)
        {
            target.ReleaseMouse();

            var t = target as EditorView;
            Vector2 mouseWorldPos = t.ScreenToWorldSpace(evt.localMousePosition);
            Vector2 mouseSnappedWorldPos = t.SnapWorldPos(mouseWorldPos);

            EditorStatus.Construct lastConstructMode = m_constructMode;
            switch (m_constructMode)
            {
                case EditorStatus.Construct.Idle: //start construction
                {
                    switch (evt.button)
                    {
                        case 0: //left mousebutton
                            if (!evt.ctrlKey) //ctrl triggers selection, don't start construction
                            {
                                if (!m_editorModes[(int)m_mode].ClearSelection()) //clear current selection
                                {
                                    if (!m_editorModes[(int)m_mode].StartConstruction(mouseSnappedWorldPos))
                                        m_constructMode = EditorStatus.Construct.Constructing;
                                }
                            }
                            else
                            {
                                //select single element, add to current selection
                                m_editorModes[(int)m_mode].SingleSelection();
                            }

                            break;

                        case 1: //right mousebutton
                            if (!evt.ctrlKey)
                                m_editorModes[(int)m_mode].EditObject(t);
                            else
                                m_editorModes[(int)m_mode].DeleteObject();
                            break;

                        case 2: //middle mousebutton
                            if (!evt.ctrlKey)
                                m_editorModes[(int)m_mode].ModifyObject(mouseWorldPos, t);
                            else
                                m_editorModes[(int)m_mode].ModifyObjectAlt(mouseWorldPos, t);
                            break;

                        default:
                            break;
                    }
                }
                    break;

                case EditorStatus.Construct.Constructing: //in construction
                    if (evt.button == 0) //left mousebutton
                    {
                        if (m_editorModes[(int)m_mode].ProgressConstruction(mouseSnappedWorldPos))
                            m_constructMode = EditorStatus.Construct.Idle; // construction finished
                    }
                    else if (evt.button == 1) //right mousebutton
                    {
                        if (m_editorModes[(int)m_mode].RevertConstruction())
                            m_constructMode = EditorStatus.Construct.Idle; // construction aborted
                    }

                    break;

                case EditorStatus.Construct.Dragging: // finish drag mode
                    if (evt.button == 0) //left mousebutton
                    {
                        m_editorModes[(int)m_mode].FinishDrag(mouseSnappedWorldPos);
                        m_constructMode = EditorStatus.Construct.Idle;
                    }
                    else if (evt.button == 1) //right mousebutton
                    {
                        m_editorModes[(int)m_mode].AbortDrag();
                        //m_constructMode will be set to idle with release of left mousebutton only
                    }

                    break;

                case EditorStatus.Construct.Selecting: // finish selection mode
                    if (evt.button == 0) //left mousebutton
                    {
                        m_editorModes[(int)m_mode].FinishSelection();
                        m_constructMode = EditorStatus.Construct.Idle;
                    }

                    break;

                case EditorStatus.Construct.Moving: // finish move mode
                    if (evt.button == 2) //middle mousebutton
                    {
                        m_constructMode = EditorStatus.Construct.Idle;
                    }

                    break;

                default:
                    break;
            }

            if (m_constructMode != lastConstructMode)
            {
                EditorEventBus.Instance.ConstructionModeChanged.Raise(m_constructMode);
            }
        }

        private void OnMouseDown(MouseDownEvent evt)
        {
            target.CaptureMouse();
        }

        private void InitializeActiveMode()
        {
            m_editorModes[(int)m_mode].Initialize();
            m_constructMode = EditorStatus.Construct.Idle;
            EditorEventBus.Instance.ModeChanged.Raise(m_mode);
            EditorEventBus.Instance.ConstructionModeChanged.Raise(m_constructMode);
        }

        public void SetMode(EditorStatus.Mode mode, bool force = false)
        {
            if (mode != m_mode || force)
            {
                m_editorModes[(int)m_mode].Drawer.SetEnabled(false);
                m_mode = mode;
                InitializeActiveMode();
                m_editorModes[(int)m_mode].Drawer.SetEnabled(true);
            }
        }

        public Vector2 GetMapMin()
        {
            return m_mapData.Min();
        }

        public Vector2 GetMapMax()
        {
            return m_mapData.Max();
        }
        
        /// <inheritdoc/>
        public IReadOnlyDictionary<string, int> GetNameCounts(Type dataType) => GetNameCounts(dataType, null);

        /// <inheritdoc/>
        public IReadOnlyDictionary<string, int> GetNameCounts(Type dataType, Func<int, bool> typeFilter)
        {
            if (dataType == typeof(Segment))
                return m_mapData.GetSegmentNames();
            if (dataType == typeof(Region))
                return m_mapData.GetRegionNames();
            if (dataType == typeof(MapObject))
                return m_mapData.GetObjectNames(typeFilter);
            if (dataType == typeof(Way))
                return m_mapData.GetWayNames();

            return new Dictionary<string, int>();
        }

        private MapChangeFlags m_pendingChanges;
        private bool m_changeFlushScheduled;

        private void OnItemEdited() => m_mapData.NotifyChanged(MapChangeFlags.Edited);

        // Changes are collected and announced once per editor update, so a single user action that changes
        // many items (e.g. removing a vertex and its segments) raises one MapChanged.
        private void OnMapDataChanged(MapChangeFlags flags)
        {
            m_pendingChanges |= flags;
            if (m_changeFlushScheduled)
                return;

            m_changeFlushScheduled = true;
            if (target != null)
                target.schedule.Execute(FlushMapChanges);
            else
                FlushMapChanges();
        }

        private void FlushMapChanges()
        {
            MapChangeFlags flags = m_pendingChanges;
            m_pendingChanges = MapChangeFlags.None;
            m_changeFlushScheduled = false;
            if (flags != MapChangeFlags.None)
                EditorEventBus.Instance.MapChanged.Raise(new MapChangedArgs(this, flags, ScopeId.Default));
        }

        private void OnLoadMap(IMapLoader loader, string name)
        {
            if (loader != null && !string.IsNullOrWhiteSpace(name))
            {
                m_mapData?.Load(loader, name);
                InitializeActiveMode(); //map data has changed rebuild all dependent structures
            }
        }

        private void OnWriteMap(IMapWriter writer, string name)
        {
            if (writer != null && !string.IsNullOrWhiteSpace(name))
                m_mapData?.Write(writer, name);
        }

        private void OnSavePrefs(IPrefsProvider prefsProvider)
        {
            if (prefsProvider == null)
            {
                Debug.LogWarning("EditorManipulator.OnSavePrefs: no IPrefsProvider set, skipping save.");
                return;
            }

            m_mapData?.Write(prefsProvider.GetMapWriter(), prefsProvider.GetDefaultMapName());
            prefsProvider.SetFloat("uWED::EditorManipulator::mode", (int)m_mode);
        }

        private void OnLoadPrefs(IPrefsProvider prefsProvider)
        {
            Debug.Log("EditorManipulator.OnLoadPrefs");
            if (prefsProvider == null)
            {
                Debug.LogWarning("EditorManipulator.OnLoadPrefs: no IPrefsProvider set, skipping load.");
                return;
            }

            m_mapData?.Load(prefsProvider.GetMapLoader(), prefsProvider.GetDefaultMapName());
            EditorStatus.Mode mode = (EditorStatus.Mode)prefsProvider.GetFloat("uWED::EditorManipulator::mode", (float)m_mode);
            SetMode(mode, true);

        }

    }
}