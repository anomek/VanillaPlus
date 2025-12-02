using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Classes;
using KamiToolKit.Classes.Controllers;
using KamiToolKit.Nodes;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VanillaPlus.Classes;

namespace VanillaPlus.Features.GearSetList;

public unsafe class GearSetList : GameModification {

    private readonly static int ADDON_WIDTH_EXTENSION = 48;

    private AddonController<AddonGearSetList>? gearSetListController;
    private List<TextureButtonNode> nodes = [];

    public override ModificationInfo ModificationInfo => new() {
        DisplayName = "Gear Set List Reordering Helper",
        Description = "Adds buttons to faster reorder gear set list",
        Type = ModificationType.UserInterface,
        Authors = ["Anomek"],
        ChangeLog = [
            new ChangeLogInfo(1, "Initial implementation")
        ],
    };

    public override void OnEnable() {
        gearSetListController = new AddonController<AddonGearSetList>("GearSetList");
        gearSetListController.OnAttach += AttachNodes;
        gearSetListController.OnDetach += DetachNodes;
        gearSetListController.Enable();
    }

    public override void OnDisable() {
        gearSetListController?.Dispose();
        gearSetListController = null;
    }

    private void AttachNodes(AddonGearSetList* addon) {
        ExtendAddonWidth(addon, ADDON_WIDTH_EXTENSION);

        var listNode = (AtkComponentNode*)addon->GetNodeById(7);
        if (listNode is null) return;

        var listComponent = (AtkComponentList*)listNode->Component;
        if (listComponent is null) return;

        foreach (uint nodeId in Enumerable.Range(51001, 18).Prepend(5)) {
            var listItemRenderer = listComponent->UldManager.SearchNodeById<AtkComponentNode>(nodeId);
            if (listItemRenderer is null) continue;
            var listItemRendererComponent = (AtkComponentListItemRenderer*)listItemRenderer->Component;
            if (listItemRendererComponent is null) continue;
            var targetPart = listItemRendererComponent->UldManager.SearchNodeById(14);
            if (targetPart is null) continue;

            var imageNode = new TextureButtonNode {
                TexturePath = "ui/uld/Social_hr1.tex",
                TextureCoordinates = new Vector2(84.0f, 0f),
                TextureSize = new Vector2(36f, 20f),
                Size = new Vector2(36.0f, 20.0f),
                Position = new Vector2(310f, 5),
                Scale = new Vector2(0.70f, 0.70f),
            };
            imageNode.AttachNode(targetPart, NodePosition.AfterTarget);
            imageNode.OnClick = () => MoveGearSetUp(listItemRendererComponent);
            nodes.Add(imageNode);

            imageNode = new TextureButtonNode {
                TexturePath = "ui/uld/Social_hr1.tex",
                TextureCoordinates = new Vector2(84.0f, 20f),
                TextureSize = new Vector2(36f, 20f),
                Size = new Vector2(36.0f, 20.0f),
                Position = new Vector2(335f, 5f),
                Scale = new Vector2(0.70f, 0.70f),
            };
            imageNode.AttachNode(targetPart, NodePosition.AfterTarget);
            imageNode.OnClick = () => MoveGearSetDown(listItemRendererComponent);
            nodes.Add(imageNode);
        }
    }
    private void DetachNodes(AddonGearSetList* addon) {
        ExtendAddonWidth(addon, -ADDON_WIDTH_EXTENSION);
        foreach (var node in nodes) {
            node.Dispose();
        }

        nodes.Clear();
    }

    private void ExtendAddonWidth(AddonGearSetList* addon, int delta) {
        ExtendComponentWidth(getUldManager(addon), delta, [1, 5, 6, 7, 8, 11], [2, 10]);
        ExtendComponentWidth(getUldManager(addon, 11), delta, [2, 8, 9, 10, 11, 12], [5, 6, 7]);
        ExtendComponentWidth(getUldManager(addon, 7), delta, [2, 3, 6], [4]);
        ExtendComponentWidth(getUldManager(addon, 7, 2), delta, [2], []);
        ExtendComponentWidth(getUldManager(addon, 7, 3), delta, [2], []);
    }

    private AtkUldManager* getUldManager(AddonGearSetList* addon, params uint[] componentNodeId) {
        var uldManager = &addon->UldManager;

        foreach (var nodeId in componentNodeId) {
            var node = uldManager->SearchNodeById<AtkComponentNode>(nodeId);
            if (node == null) return null;
            var component = node->Component;
            if (component == null) return null;
            uldManager = &component->UldManager;
        }
        return uldManager;
    }

    private void ExtendComponentWidth(AtkUldManager* manager, int delta, List<uint> extend, List<uint> move) {
        if (manager == null) return;
        foreach (var nodeId in extend) {
            AddWidth(manager->SearchNodeById(nodeId), delta);
        }
        foreach (var nodeId in move) {
            Move(manager->SearchNodeById(nodeId), delta);
        }
    }

    private void AddWidth(AtkResNode* node, int delta) {
        if (node == null) {
            Services.PluginLog.Info("extend null");
            return;
        }
        node->SetWidth((ushort)(node->GetWidth() + delta));
    }

    private void Move(AtkResNode* node, int delta) {
        if (node == null) return;
        node->SetXShort((short)(node->GetXShort() + delta));
    }

    private void MoveGearSetUp(AtkComponentListItemRenderer* renderer) {
        var index = renderer->ListItemIndex;
        AgentGearSet.Instance()->MoveSetUp(index);
    }

    private void MoveGearSetDown(AtkComponentListItemRenderer* renderer) {
        var index = renderer->ListItemIndex;
        AgentGearSet.Instance()->MoveSetDown(index);
    }
}
