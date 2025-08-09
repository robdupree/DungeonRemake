// TileSelectionManager.cs - Instant Persistent Marker System
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TileSelectionManager : MonoBehaviour
{
    [Header("References")]
    public Tilemap tilemap;

    [Header("DK Marker Settings")]
    [Tooltip("Farbe der Tile-Markierungen")]
    public Color dkMarkerColor = Color.yellow;

    [Tooltip("Stärke der Markierungen")]
    [Range(0f, 10f)]
    public float dkMarkerStrength = 4f;

    [Header("Tile Detection")]
    [Tooltip("Layer der Tile-Meshes")]
    public LayerMask dkTileLayer = 1 << 6; // "Wall" Layer

    [Tooltip("Tag der Tile-Meshes")]
    public string dkTileTag = "TilemapCollider";

    // DK Internal - Persistente Markierungen
    private HashSet<Vector3Int> dkSelectedTiles = new HashSet<Vector3Int>();
    private Dictionary<Vector3Int, string> lastKnownRendererIds = new Dictionary<Vector3Int, string>();

    void Start()
    {
        StartCoroutine(DK_MonitorRendererChanges());
        DK_RegisterTilemapCallbacks();
    }

    void Update()
    {
        DK_EnsureAllMarkersVisible();

        // ULTRA-AGGRESSIV: Jeder Frame sofortige Prüfung
        DK_InstantApplyMarkingsToNewRenderers();
    }

    void LateUpdate()
    {
        // FRAME-END: Nochmalige Prüfung nach allen anderen Updates
        DK_InstantApplyMarkingsToNewRenderers();
    }

    void OnDestroy()
    {
        DK_UnregisterTilemapCallbacks();
    }

    #region Public API

    public void ToggleTileSelection(Vector3Int gridPos)
    {
        //  Debug.Log($"[DK] === TILE SELECTION REQUEST: {gridPos} ===");

        if (dkSelectedTiles.Contains(gridPos))
        {
            RemoveSelection(gridPos);
        }
        else
        {
            AddSelection(gridPos);
        }
    }

    public void AddSelection(Vector3Int gridPos)
    {
        if (dkSelectedTiles.Add(gridPos))
        {
            // SOFORTIGE erste Anwendung
            DK_InstantApplyMarking(gridPos);

            // BACKUP: Robust Retry-System als Fallback
            StartCoroutine(DK_ActivateMarkersWithRetry(gridPos));

            Debug.Log($"[DK TileSelectionManager] Tile {gridPos} markiert (INSTANT + Backup)");
        }
    }

    public void RemoveSelection(Vector3Int gridPos)
    {
        if (dkSelectedTiles.Remove(gridPos))
        {
            StartCoroutine(DK_DeactivateMarkersWithRetry(gridPos));
            //  Debug.Log($"[DK TileSelectionManager] Tile {gridPos} demarkiert");
        }
    }

    public void RemoveHighlightAt(Vector3Int pos)
    {
        RemoveSelection(pos);
    }

    public void ClearAllSelections()
    {
        foreach (var tilePos in dkSelectedTiles.ToList())
        {
            StartCoroutine(DK_DeactivateMarkersWithRetry(tilePos));
        }

        dkSelectedTiles.Clear();
        //  Debug.Log("[DK TileSelectionManager] Alle Markierungen entfernt");
    }

    public List<Vector3Int> GetSelectedTiles()
    {
        return new List<Vector3Int>(dkSelectedTiles);
    }

    #endregion

    #region Instant Marking System

    void DK_RegisterTilemapCallbacks()
    {
        if (tilemap != null)
        {
            StartCoroutine(DK_InstantMarkingMonitor());
            //   Debug.Log("[DK] Instant-Monitoring gestartet");
        }
    }

    void DK_UnregisterTilemapCallbacks()
    {
        // Cleanup
    }

    IEnumerator DK_InstantMarkingMonitor()
    {
        while (true)
        {
            // EXTREM AGGRESSIV: Jeder Frame!
            yield return null;

            DK_InstantApplyMarkingsToNewRenderers();
        }
    }

    void DK_InstantApplyMarkingsToNewRenderers()
    {
        foreach (var tilePos in dkSelectedTiles)
        {
            // CACHING: Vermeide wiederholte GetComponentsInChildren Aufrufe
            var currentRenderers = DK_FindRenderersAtPositionCached(tilePos);

            foreach (var renderer in currentRenderers)
            {
                if (renderer == null) continue;

                if (DK_MaterialSupportsMarkers(renderer.material))
                {
                    // Prüfe ob Markierung bereits aktiv ist
                    if (renderer.material.GetInt("_DK_MarkerActive") != 1)
                    {
                        // SOFORT aktivieren
                        renderer.material.SetColor("_DK_MarkerColor", dkMarkerColor);
                        renderer.material.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
                        renderer.material.SetInt("_DK_MarkerActive", 1);

                        //   Debug.Log($"[DK] ULTRA-INSTANT: Markierung aktiviert für {tilePos} auf {renderer.name}");
                    }
                }
                else if (DK_CanConvertMaterial(renderer.material))
                {
                    // INSTANT Konvertierung und Markierung in einem Zug
                    DK_UltraInstantConvertAndMark(renderer, tilePos);
                }
            }
        }
    }

    // PERFORMANCE: Gecachte Renderer-Suche
    private Dictionary<Vector3Int, List<MeshRenderer>> rendererCache = new Dictionary<Vector3Int, List<MeshRenderer>>();
    private int lastCacheFrame = -1;

    List<MeshRenderer> DK_FindRenderersAtPositionCached(Vector3Int tilePos)
    {
        // Cache nur für aktuellen Frame gültig
        if (lastCacheFrame != Time.frameCount)
        {
            rendererCache.Clear();
            lastCacheFrame = Time.frameCount;
        }

        if (rendererCache.TryGetValue(tilePos, out var cachedRenderers))
        {
            return cachedRenderers;
        }

        var results = DK_FindRenderersAtPosition(tilePos);
        rendererCache[tilePos] = results;
        return results;
    }

    void DK_UltraInstantConvertAndMark(MeshRenderer renderer, Vector3Int tilePos)
    {
        Material originalMaterial = renderer.material;

        // SOFORTIGE Konvertierung zum DungeonKeeper/TileMarkerShader
        Shader dkShader = Shader.Find("DungeonKeeper/TileMarkerShader");
        if (dkShader == null)
        {
            //  Debug.LogError("[DK] DungeonKeeper/TileMarkerShader nicht gefunden!");
            return;
        }

        Material dkMaterial = new Material(dkShader);
        dkMaterial.name = originalMaterial.name + "_DK_UltraInstant";

        // MINIMALE Property-Kopierung für Geschwindigkeit (Standard Unity Properties + DK Properties)
        if (originalMaterial.HasProperty("_MainTex"))
        {
            dkMaterial.SetTexture("_BaseMap", originalMaterial.GetTexture("_MainTex"));
            dkMaterial.SetTexture("_MainTex", originalMaterial.GetTexture("_MainTex"));
            dkMaterial.SetTexture("_DK_MainTexture", originalMaterial.GetTexture("_MainTex"));
        }
        else if (originalMaterial.HasProperty("_BaseMap"))
        {
            dkMaterial.SetTexture("_BaseMap", originalMaterial.GetTexture("_BaseMap"));
            dkMaterial.SetTexture("_MainTex", originalMaterial.GetTexture("_BaseMap"));
            dkMaterial.SetTexture("_DK_MainTexture", originalMaterial.GetTexture("_BaseMap"));
        }

        if (originalMaterial.HasProperty("_Color"))
        {
            dkMaterial.SetColor("_BaseColor", originalMaterial.GetColor("_Color"));
            dkMaterial.SetColor("_Color", originalMaterial.GetColor("_Color"));
            dkMaterial.SetColor("_DK_BaseColor", originalMaterial.GetColor("_Color"));
        }
        else if (originalMaterial.HasProperty("_BaseColor"))
        {
            dkMaterial.SetColor("_BaseColor", originalMaterial.GetColor("_BaseColor"));
            dkMaterial.SetColor("_Color", originalMaterial.GetColor("_BaseColor"));
            dkMaterial.SetColor("_DK_BaseColor", originalMaterial.GetColor("_BaseColor"));
        }

        // LEGACY COMPATIBILITY: Kopiere Glossiness
        if (originalMaterial.HasProperty("_Glossiness"))
            dkMaterial.SetFloat("_Glossiness", originalMaterial.GetFloat("_Glossiness"));

        // INSTANT Markierung aktivieren
        dkMaterial.SetColor("_DK_MarkerColor", dkMarkerColor);
        dkMaterial.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
        dkMaterial.SetInt("_DK_MarkerActive", 1);

        // SOFORT zuweisen
        renderer.material = dkMaterial;

        //  Debug.Log($"[DK] ULTRA-INSTANT: Material konvertiert und sofort markiert für {tilePos}");
    }

    void DK_InstantConvertAndMark(MeshRenderer renderer, Vector3Int tilePos)
    {
        Material originalMaterial = renderer.material;
        Material dkMaterial = DK_ConvertToDKMaterial(originalMaterial);

        if (dkMaterial != null)
        {
            renderer.material = dkMaterial;

            dkMaterial.SetColor("_DK_MarkerColor", dkMarkerColor);
            dkMaterial.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
            dkMaterial.SetInt("_DK_MarkerActive", 1);

            // Debug.Log($"[DK] INSTANT: Material konvertiert und markiert für {tilePos}");
        }
    }

    void DK_InstantApplyMarking(Vector3Int tilePos)
    {
        // ULTRA-SCHNELL: Direkte Renderer-Suche ohne Konvertierung
        var renderers = DK_FindRenderersAtPositionCached(tilePos);

        foreach (var renderer in renderers)
        {
            if (renderer == null) continue;

            if (DK_MaterialSupportsMarkers(renderer.material))
            {
                // SOFORT aktivieren
                renderer.material.SetColor("_DK_MarkerColor", dkMarkerColor);
                renderer.material.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
                renderer.material.SetInt("_DK_MarkerActive", 1);

                //  Debug.Log($"[DK] ULTRA-INSTANT: Erste Markierung für {tilePos}");
            }
            else if (DK_CanConvertMaterial(renderer.material))
            {
                // ULTRA-INSTANT Konvertierung
                DK_UltraInstantConvertAndMark(renderer, tilePos);
            }
        }

        // ZUSÄTZLICH: Auch Renderer mit Konvertierung suchen
        var convertibleRenderers = DK_FindAndConvertRenderers(tilePos);
        foreach (var renderer in convertibleRenderers)
        {
            if (renderer != null && DK_MaterialSupportsMarkers(renderer.material))
            {
                renderer.material.SetColor("_DK_MarkerColor", dkMarkerColor);
                renderer.material.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
                renderer.material.SetInt("_DK_MarkerActive", 1);
            }
        }
    }

    #endregion

    #region Persistent Marker System

    IEnumerator DK_MonitorRendererChanges()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            foreach (var tilePos in dkSelectedTiles.ToList())
            {
                DK_CheckAndRestoreMarkerForTile(tilePos);
            }
        }
    }

    void DK_EnsureAllMarkersVisible()
    {
        if (Time.frameCount % 60 != 0) return;

        foreach (var tilePos in dkSelectedTiles.ToList())
        {
            var renderers = DK_FindRenderersAtPosition(tilePos);
            if (renderers.Count > 0)
            {
                bool anyMarkerActive = false;
                foreach (var renderer in renderers)
                {
                    if (renderer.material.HasProperty("_DK_MarkerActive") &&
                        renderer.material.GetInt("_DK_MarkerActive") == 1)
                    {
                        anyMarkerActive = true;
                        break;
                    }
                }

                if (!anyMarkerActive)
                {
                    //  Debug.Log($"[DK] Marker für {tilePos} verloren - stelle wieder her");
                    StartCoroutine(DK_ActivateMarkersWithRetry(tilePos));
                }
            }
        }
    }

    void DK_CheckAndRestoreMarkerForTile(Vector3Int tilePos)
    {
        var currentRenderers = DK_FindRenderersAtPosition(tilePos);
        string currentRendererId = DK_GetRendererIdentifier(currentRenderers);

        if (lastKnownRendererIds.TryGetValue(tilePos, out string lastRendererId))
        {
            if (currentRendererId != lastRendererId)
            {
                //  Debug.Log($"[DK] Renderer-Änderung erkannt für {tilePos}");

                if (currentRenderers.Count > 0)
                {
                    StartCoroutine(DK_RestoreMarkerAfterRendererChange(tilePos));
                }
            }
        }

        lastKnownRendererIds[tilePos] = currentRendererId;
    }

    string DK_GetRendererIdentifier(List<MeshRenderer> renderers)
    {
        if (renderers.Count == 0) return "NONE";

        var ids = renderers
            .Where(r => r != null)
            .Select(r => r.GetInstanceID().ToString())
            .OrderBy(id => id);

        return string.Join(",", ids);
    }

    IEnumerator DK_RestoreMarkerAfterRendererChange(Vector3Int tilePos)
    {
        // Debug.Log($"[DK] Stelle Markierung für {tilePos} wieder her");

        yield return new WaitForSeconds(0.1f);

        var renderers = DK_FindAndConvertRenderers(tilePos);

        if (renderers.Count > 0)
        {
            yield return new WaitForEndOfFrame();

            bool success = DK_ApplyMarkersToRenderers(renderers, tilePos, true);

            if (success)
            {
                //  Debug.Log($"[DK] Markierung erfolgreich wiederhergestellt für {tilePos}");
            }
        }
    }

    #endregion

    #region Robust Marker Activation

    IEnumerator DK_ActivateMarkersWithRetry(Vector3Int tilePos)
    {
        int maxRetries = 3;
        int attempt = 0;
        bool success = false;

        while (attempt < maxRetries && !success)
        {
            attempt++;
            //  Debug.Log($"[DK] Marker-Aktivierung Versuch {attempt}/{maxRetries} für {tilePos}");

            var renderers = DK_FindAndConvertRenderers(tilePos);

            if (attempt == 1)
            {
                yield return new WaitForEndOfFrame();
            }

            if (renderers.Count > 0)
            {
                success = DK_ApplyMarkersToRenderers(renderers, tilePos, true);
            }

            if (!success && attempt < maxRetries)
            {
                yield return new WaitForSeconds(0.1f);
            }
        }

        if (!success)
        {
            //  Debug.LogError($"[DK] Marker-Aktivierung für {tilePos} fehlgeschlagen!");
        }
    }

    IEnumerator DK_DeactivateMarkersWithRetry(Vector3Int tilePos)
    {
        int maxRetries = 2;
        int attempt = 0;
        bool success = false;

        while (attempt < maxRetries && !success)
        {
            attempt++;
            var renderers = DK_FindRenderersAtPosition(tilePos);

            if (renderers.Count > 0)
            {
                success = DK_ApplyMarkersToRenderers(renderers, tilePos, false);
            }

            if (!success && attempt < maxRetries)
            {
                yield return new WaitForSeconds(0.05f);
            }
        }
    }

    bool DK_ApplyMarkersToRenderers(List<MeshRenderer> renderers, Vector3Int tilePos, bool activate)
    {
        int successCount = 0;

        foreach (var renderer in renderers)
        {
            if (renderer == null) continue;

            Material material = renderer.material;

            if (DK_MaterialSupportsMarkers(material))
            {
                if (activate)
                {
                    material.SetColor("_DK_MarkerColor", dkMarkerColor);
                    material.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
                    material.SetInt("_DK_MarkerActive", 1);
                }
                else
                {
                    material.SetInt("_DK_MarkerActive", 0);
                    material.SetFloat("_DK_MarkerStrength", 0f);
                }

                successCount++;
            }
        }

        return successCount > 0;
    }

    #endregion

    #region Runtime Renderer Finding

    List<MeshRenderer> DK_FindAndConvertRenderers(Vector3Int tilePos)
    {
        var results = new List<MeshRenderer>();

        MeshRenderer[] allRenderers = tilemap.GetComponentsInChildren<MeshRenderer>();

        foreach (var renderer in allRenderers)
        {
            if (renderer == null) continue;

            bool hasLayer = ((1 << renderer.gameObject.layer) & dkTileLayer) != 0;
            bool hasTag = renderer.gameObject.CompareTag(dkTileTag);

            if (!hasLayer || !hasTag) continue;

            Vector3Int rendererTilePos = tilemap.WorldToCell(renderer.transform.position);
            if (rendererTilePos != tilePos) continue;

            Material currentMaterial = renderer.material;

            if (DK_MaterialSupportsMarkers(currentMaterial))
            {
                results.Add(renderer);
            }
            else if (DK_CanConvertMaterial(currentMaterial))
            {
                Material dkMaterial = DK_ConvertToDKMaterial(currentMaterial);
                if (dkMaterial != null)
                {
                    renderer.material = dkMaterial;
                    results.Add(renderer);
                }
            }
        }

        return results;
    }

    List<MeshRenderer> DK_FindRenderersAtPosition(Vector3Int tilePos)
    {
        var results = new List<MeshRenderer>();

        MeshRenderer[] allRenderers = tilemap.GetComponentsInChildren<MeshRenderer>();

        foreach (var renderer in allRenderers)
        {
            if (renderer == null) continue;

            bool hasLayer = ((1 << renderer.gameObject.layer) & dkTileLayer) != 0;
            bool hasTag = renderer.gameObject.CompareTag(dkTileTag);

            if (!hasLayer || !hasTag) continue;

            Vector3Int rendererTilePos = tilemap.WorldToCell(renderer.transform.position);
            if (rendererTilePos != tilePos) continue;

            if (DK_MaterialSupportsMarkers(renderer.material))
            {
                results.Add(renderer);
            }
        }

        return results;
    }

    bool DK_CanConvertMaterial(Material material)
    {
        if (material == null) return false;

        string materialName = material.name.ToLower();

        bool isEarthMaterial = materialName.Contains("earth") ||
                              materialName.Contains("wall") ||
                              materialName.Contains("tile");

        bool isStandardMaterial = material.shader.name.Contains("URP/Lit") ||
                                 material.shader.name.Contains("Standard") ||
                                 material.shader.name.Contains("Universal Render Pipeline");

        return isEarthMaterial && isStandardMaterial;
    }

    Material DK_ConvertToDKMaterial(Material originalMaterial)
    {
        Shader dkShader = Shader.Find("DungeonKeeper/TileMarkerShader");
        if (dkShader == null)
        {
            Debug.LogError("[DK] DungeonKeeper/TileMarkerShader nicht gefunden!");
            return null;
        }

        Material dkMaterial = new Material(dkShader);
        dkMaterial.name = originalMaterial.name + "_DK_Converted";

        DK_CopyMaterialProperties(originalMaterial, dkMaterial);

        dkMaterial.SetColor("_DK_MarkerColor", dkMarkerColor);
        dkMaterial.SetFloat("_DK_MarkerStrength", 0f);
        dkMaterial.SetInt("_DK_MarkerActive", 0);

        return dkMaterial;
    }

    void DK_CopyMaterialProperties(Material source, Material target)
    {
        // === STANDARD UNITY PROPERTIES MAPPING ===

        // Base Map (Albedo) - Beide Richtungen für Kompatibilität
        if (source.HasProperty("_MainTex") && target.HasProperty("_BaseMap"))
        {
            target.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
        }
        else if (source.HasProperty("_BaseMap") && target.HasProperty("_BaseMap"))
        {
            target.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
        }

        // DK COMPATIBILITY: Kopiere auch zu DK Properties
        if (source.HasProperty("_MainTex") && target.HasProperty("_DK_MainTexture"))
        {
            target.SetTexture("_DK_MainTexture", source.GetTexture("_MainTex"));
        }
        else if (source.HasProperty("_BaseMap") && target.HasProperty("_DK_MainTexture"))
        {
            target.SetTexture("_DK_MainTexture", source.GetTexture("_BaseMap"));
        }

        // LEGACY COMPATIBILITY: Kopiere auch zu _MainTex
        if (source.HasProperty("_MainTex") && target.HasProperty("_MainTex"))
        {
            target.SetTexture("_MainTex", source.GetTexture("_MainTex"));
        }
        else if (source.HasProperty("_BaseMap") && target.HasProperty("_MainTex"))
        {
            target.SetTexture("_MainTex", source.GetTexture("_BaseMap"));
        }

        // Base Color - Beide Richtungen für Kompatibilität
        if (source.HasProperty("_Color") && target.HasProperty("_BaseColor"))
        {
            target.SetColor("_BaseColor", source.GetColor("_Color"));
        }
        else if (source.HasProperty("_BaseColor") && target.HasProperty("_BaseColor"))
        {
            target.SetColor("_BaseColor", source.GetColor("_BaseColor"));
        }

        // DK COMPATIBILITY: Kopiere auch zu DK Properties
        if (source.HasProperty("_Color") && target.HasProperty("_DK_BaseColor"))
        {
            target.SetColor("_DK_BaseColor", source.GetColor("_Color"));
        }
        else if (source.HasProperty("_BaseColor") && target.HasProperty("_DK_BaseColor"))
        {
            target.SetColor("_DK_BaseColor", source.GetColor("_BaseColor"));
        }

        // LEGACY COMPATIBILITY: Kopiere auch zu _Color
        if (source.HasProperty("_Color") && target.HasProperty("_Color"))
        {
            target.SetColor("_Color", source.GetColor("_Color"));
        }
        else if (source.HasProperty("_BaseColor") && target.HasProperty("_Color"))
        {
            target.SetColor("_Color", source.GetColor("_BaseColor"));
        }

        // Normal Map
        if (source.HasProperty("_BumpMap") && target.HasProperty("_BumpMap"))
        {
            Texture normalTex = source.GetTexture("_BumpMap");
            target.SetTexture("_BumpMap", normalTex);

            // Aktiviere Keyword nur wenn Texture zugewiesen
            if (normalTex != null)
            {
                target.EnableKeyword("_NORMALMAP");
            }
        }

        // DK COMPATIBILITY: Kopiere auch zu DK Properties
        if (source.HasProperty("_BumpMap") && target.HasProperty("_DK_NormalMap"))
        {
            target.SetTexture("_DK_NormalMap", source.GetTexture("_BumpMap"));
        }
        else if (source.HasProperty("_NormalMap") && target.HasProperty("_DK_NormalMap"))
        {
            target.SetTexture("_DK_NormalMap", source.GetTexture("_NormalMap"));
        }

        // Metallic/Roughness
        if (source.HasProperty("_MetallicGlossMap") && target.HasProperty("_MetallicGlossMap"))
        {
            Texture metallicTex = source.GetTexture("_MetallicGlossMap");
            target.SetTexture("_MetallicGlossMap", metallicTex);

            if (metallicTex != null)
            {
                target.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
        }

        if (source.HasProperty("_Metallic") && target.HasProperty("_Metallic"))
        {
            target.SetFloat("_Metallic", source.GetFloat("_Metallic"));
        }

        // Smoothness - Beide neue und alte Properties
        if (source.HasProperty("_Smoothness") && target.HasProperty("_Smoothness"))
        {
            target.SetFloat("_Smoothness", source.GetFloat("_Smoothness"));
        }

        // LEGACY COMPATIBILITY: _Glossiness zu _Smoothness
        if (source.HasProperty("_Glossiness") && target.HasProperty("_Smoothness"))
        {
            target.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
        }
        if (source.HasProperty("_Glossiness") && target.HasProperty("_Glossiness"))
        {
            target.SetFloat("_Glossiness", source.GetFloat("_Glossiness"));
        }

        // Emission
        if (source.HasProperty("_EmissionMap") && target.HasProperty("_EmissionMap"))
        {
            Texture emissionTex = source.GetTexture("_EmissionMap");
            target.SetTexture("_EmissionMap", emissionTex);

            if (emissionTex != null)
            {
                target.EnableKeyword("_EMISSION");
            }
        }

        if (source.HasProperty("_EmissionColor") && target.HasProperty("_EmissionColor"))
        {
            target.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
        }

        // Occlusion
        if (source.HasProperty("_OcclusionMap") && target.HasProperty("_OcclusionMap"))
        {
            Texture occlusionTex = source.GetTexture("_OcclusionMap");
            target.SetTexture("_OcclusionMap", occlusionTex);

            if (occlusionTex != null)
            {
                target.EnableKeyword("_OCCLUSIONMAP");
            }
        }

        if (source.HasProperty("_OcclusionStrength") && target.HasProperty("_OcclusionStrength"))
        {
            target.SetFloat("_OcclusionStrength", source.GetFloat("_OcclusionStrength"));
        }
    }

    bool DK_MaterialSupportsMarkers(Material material)
    {
        if (material == null) return false;

        // Prüfe auf DungeonKeeper/TileMarkerShader UND die DK Marker Properties
        bool isDKShader = material.shader.name == "DungeonKeeper/TileMarkerShader";
        bool hasMarkerProps = material.HasProperty("_DK_MarkerActive") &&
                             material.HasProperty("_DK_MarkerColor") &&
                             material.HasProperty("_DK_MarkerStrength");

        if (isDKShader && hasMarkerProps)
        {
            //  Debug.Log($"[DK] Material {material.name} unterstützt Marker - Shader: {material.shader.name}");
            return true;
        }
        else if (isDKShader && !hasMarkerProps)
        {
            //  Debug.LogWarning($"[DK] Material {material.name} hat DK Shader aber keine Marker Properties!");
        }

        return false;
    }

    #endregion

    #region Debug Methods

    [ContextMenu("DK Debug: Test Ultra Instant")]
    public void DK_DebugTestUltraInstant()
    {
        //  Debug.Log("[DK] === TESTE ULTRA-INSTANT MARKING ===");

        Vector3Int testPos = new Vector3Int(0, 0, 0);

        //  Debug.Log($"[DK] Teste ULTRA-INSTANT für {testPos}");

        // Zeige Render-Performance
        float startTime = Time.realtimeSinceStartup;

        DK_InstantApplyMarking(testPos);

        float endTime = Time.realtimeSinceStartup;
        float duration = (endTime - startTime) * 1000f; // in Millisekunden

        //  Debug.Log($"[DK] ULTRA-INSTANT Markierung dauerte {duration:F2}ms");

        // Prüfe Ergebnis
        var renderers = DK_FindRenderersAtPositionCached(testPos);
        foreach (var renderer in renderers)
        {
            if (renderer.material.HasProperty("_DK_MarkerActive"))
            {
                bool isActive = renderer.material.GetInt("_DK_MarkerActive") == 1;
                Debug.Log($"[DK] Renderer {renderer.name}: Marker aktiv = {isActive}");
            }
        }
    }

    [ContextMenu("DK Debug: Test Instant Marking")]
    public void DK_DebugTestInstantMarking()
    {
        //  Debug.Log("[DK] === TESTE INSTANT MARKING ===");

        Vector3Int testPos = new Vector3Int(0, 0, 0);

        var beforeRenderers = DK_FindRenderersAtPosition(testPos);
        //  Debug.Log($"[DK] Renderer vor Markierung: {beforeRenderers.Count}");

        DK_InstantApplyMarking(testPos);

        var afterRenderers = DK_FindRenderersAtPosition(testPos);
        // Debug.Log($"[DK] Renderer nach Markierung: {afterRenderers.Count}");

        foreach (var renderer in afterRenderers)
        {
            if (renderer.material.HasProperty("_DK_MarkerActive"))
            {
                bool isActive = renderer.material.GetInt("_DK_MarkerActive") == 1;
                //    Debug.Log($"[DK] Renderer {renderer.name}: Marker aktiv = {isActive}");
            }
        }
    }

    [ContextMenu("DK Debug: Sync All Marked Tiles")]
    public void DK_DebugSyncAllMarkedTiles()
    {
        //  Debug.Log("[DK] === SYNCHRONISIERE ALLE MARKIERTEN TILES ===");

        int syncedCount = 0;

        foreach (var kvp in DigManager.Instance.tileMap)
        {
            Vector3Int pos = kvp.Key;
            var tileData = kvp.Value;

            if (tileData.State == TileState.Wall_Marked || tileData.State == TileState.Wall_BeingDug)
            {
                if (!dkSelectedTiles.Contains(pos))
                {
                    //  Debug.Log($"[DK] Sync: {pos} ist markiert aber nicht visuell - füge hinzu");
                    AddSelection(pos);
                    syncedCount++;
                }
            }
        }

        //  Debug.Log($"[DK] {syncedCount} Tiles synchronisiert");
    }

    [ContextMenu("DK Debug: Show Material Info")]
    public void DK_DebugShowMaterialInfo()
    {
        //  Debug.Log("[DK] === MATERIAL INFORMATION ===");

        MeshRenderer[] allRenderers = tilemap.GetComponentsInChildren<MeshRenderer>();
        var materialCounts = new Dictionary<string, int>();
        var shaderCounts = new Dictionary<string, int>();

        foreach (var renderer in allRenderers)
        {
            if (renderer == null) continue;

            bool hasLayer = ((1 << renderer.gameObject.layer) & dkTileLayer) != 0;
            bool hasTag = renderer.gameObject.CompareTag(dkTileTag);

            if (hasLayer && hasTag)
            {
                string materialName = renderer.material.name;
                string shaderName = renderer.material.shader.name;

                if (!materialCounts.ContainsKey(materialName))
                {
                    materialCounts[materialName] = 0;
                }
                materialCounts[materialName]++;

                if (!shaderCounts.ContainsKey(shaderName))
                {
                    shaderCounts[shaderName] = 0;
                }
                shaderCounts[shaderName]++;

                // Prüfe DK Marker Support
                bool supportsMarkers = DK_MaterialSupportsMarkers(renderer.material);
                bool canConvert = DK_CanConvertMaterial(renderer.material);

               /* Debug.Log($"[DK] Material: {materialName} | Shader: {shaderName} | " +
                         $"SupportsMarkers: {supportsMarkers} | CanConvert: {canConvert}"); */

                // Zeige verfügbare Properties
                if (renderer.material.HasProperty("_DK_MarkerActive"))
                {
                    int markerActive = renderer.material.GetInt("_DK_MarkerActive");
                    //  Debug.Log($"[DK]   _DK_MarkerActive = {markerActive}");
                }
                else
                {
                    //  Debug.Log($"[DK]   _DK_MarkerActive NICHT VERFÜGBAR");
                }
            }
        }

        Debug.Log($"[DK] === MATERIAL SUMMARY ===");
        foreach (var kvp in materialCounts.OrderByDescending(x => x.Value))
        {
            //  Debug.Log($"[DK] Material: {kvp.Key} - {kvp.Value}x");
        }

        Debug.Log($"[DK] === SHADER SUMMARY ===");
        foreach (var kvp in shaderCounts.OrderByDescending(x => x.Value))
        {
            // Debug.Log($"[DK] Shader: {kvp.Key} - {kvp.Value}x");
        }
    }

    [ContextMenu("DK Debug: Test Marking System")]
    public void DK_DebugTestMarkingSystem()
    {
        // Debug.Log("[DK] === TESTE MARKING SYSTEM ===");

        Vector3Int testPos = new Vector3Int(0, 0, 0);
        //  Debug.Log($"[DK] Teste Markierung für Position {testPos}");

        // Schritt 1: Finde Renderer
        var renderers = DK_FindRenderersAtPosition(testPos);
        // Debug.Log($"[DK] Gefundene Renderer: {renderers.Count}");

        foreach (var renderer in renderers)
        {
            //  Debug.Log($"[DK] Renderer: {renderer.name}");
            //  Debug.Log($"[DK]   Material: {renderer.material.name}");
            // Debug.Log($"[DK]   Shader: {renderer.material.shader.name}");
            //  Debug.Log($"[DK]   SupportsMarkers: {DK_MaterialSupportsMarkers(renderer.material)}");
            //  Debug.Log($"[DK]   CanConvert: {DK_CanConvertMaterial(renderer.material)}");

            // Zeige alle verfügbaren Properties
            var shader = renderer.material.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                string propName = shader.GetPropertyName(i);
                if (propName.Contains("DK"))
                {
                    // Debug.Log($"[DK]   Property: {propName}");
                }
            }
        }

        // Schritt 2: Teste Konvertierung
        var convertibleRenderers = DK_FindAndConvertRenderers(testPos);
        //  Debug.Log($"[DK] Konvertierbare Renderer nach Konvertierung: {convertibleRenderers.Count}");

        // Schritt 3: Teste Markierung
        foreach (var renderer in convertibleRenderers)
        {
            if (DK_MaterialSupportsMarkers(renderer.material))
            {
                // Debug.Log($"[DK] Aktiviere Markierung für {renderer.name}");

                renderer.material.SetColor("_DK_MarkerColor", Color.yellow);
                renderer.material.SetFloat("_DK_MarkerStrength", 5f);
                renderer.material.SetInt("_DK_MarkerActive", 1);

                // Prüfe ob erfolgreich
                int markerActive = renderer.material.GetInt("_DK_MarkerActive");
                // Debug.Log($"[DK] Markierung gesetzt: _DK_MarkerActive = {markerActive}");
            }
        }
    }

    #endregion

    void OnValidate()
    {
        if (Application.isPlaying && dkSelectedTiles.Count > 0)
        {
            foreach (var tilePos in dkSelectedTiles)
            {
                var renderers = DK_FindRenderersAtPosition(tilePos);
                foreach (var renderer in renderers)
                {
                    if (renderer != null && DK_MaterialSupportsMarkers(renderer.material))
                    {
                        renderer.material.SetColor("_DK_MarkerColor", dkMarkerColor);
                        renderer.material.SetFloat("_DK_MarkerStrength", dkMarkerStrength);
                    }
                }
            }
        }
    }
}