using KSerialization;
using UnityEngine;

namespace Stairs
{
    public class MyTransitionLayer : TransitionDriver.OverrideLayer
    {
        public const float cos45 = 0.7071f;
        public const float upwardsMovementSpeedMultiplier = 0.9f;
        public const float downwardsMovementSpeedMultiplier = 1.5f;
        public const float scaffoldingSpeedMultiplier = 1.5f;
        public MyTransitionLayer(Navigator navigator) : base(navigator)
        {
        }
        public override void BeginTransition(Navigator navigator, Navigator.ActiveTransition transition)
        {
            base.BeginTransition(navigator, transition);
            if (transition.start != NavType.Floor || transition.end != NavType.Floor) return;

            int cell = Grid.PosToCell(navigator);
            if (transition.y == 0 && transition.x != 0) //scaffolding_alt2
            {
                if (!MyGrid.IsScaffolding(cell)) return;
                int cell_below = Grid.CellBelow(cell);
                if (Grid.Foundation[cell_below]) return;
                GameObject go = Grid.Objects[cell, (int)ObjectLayer.AttachableBuilding];
                if (go == null) return;
                if (go.PrefabID() != Patches.tag_ScaffoldingAlt2) return;
                transition.speed *= scaffoldingSpeedMultiplier;
                transition.animSpeed *= scaffoldingSpeedMultiplier;
                return;
            }

            if (transition.y != 1 && transition.y != -1) return;
            if (transition.x != 1 && transition.x != -1) return;

            int ev;
            if (transition.y > 0)
            {
                // 向上：看同高度侧边那格是不是楼梯的"右接"侧
                ev = Grid.OffsetCell(cell, transition.x, 0);
                if (transition.x > 0)
                {
                    if (MyGrid.IsRightSet(ev)) return;
                }
                else
                {
                    if (!MyGrid.IsRightSet(ev)) return;
                }
            }
            else
            {
                // 向下：看正下方那格是不是楼梯的"右接"侧
                ev = Grid.OffsetCell(cell, 0, transition.y);
                if (transition.x > 0)
                {
                    if (!MyGrid.IsRightSet(ev)) return;
                }
                else
                {
                    if (MyGrid.IsRightSet(ev)) return;
                }
            }
            if (!MyGrid.IsHypotenuse(ev)) return;

            if (transition.y > 0)
            {
                transition.speed *= upwardsMovementSpeedMultiplier * cos45;
                transition.animSpeed *= upwardsMovementSpeedMultiplier * cos45;
            }
            else
            {
                transition.speed *= downwardsMovementSpeedMultiplier * cos45;
                transition.animSpeed *= downwardsMovementSpeedMultiplier * cos45;
            }

            transition.isLooping = true;
            transition.anim = "floor_floor_1_0_loop";
            isMovingOnStaris = true;
            transitionOriginCell = cell;
            transitionTargetCell = Grid.OffsetCell(cell, transition.x, transition.y);
        }

        public override void EndTransition(Navigator navigator, Navigator.ActiveTransition transition)
        {
            base.EndTransition(navigator, transition);

            int recoveryCell = Grid.InvalidCell;
            if (isMovingOnStaris && MyGrid.Masks != null)
            {
                int currentCell = Grid.PosToCell(navigator);
                if (Grid.IsValidCell(currentCell) && MyGrid.IsHypotenuse(currentCell))
                {
                    if (Grid.IsValidCell(transitionTargetCell) && !MyGrid.IsHypotenuse(transitionTargetCell))
                    {
                        recoveryCell = transitionTargetCell;
                    }
                    else if (Grid.IsValidCell(transitionOriginCell) && !MyGrid.IsHypotenuse(transitionOriginCell))
                    {
                        recoveryCell = transitionOriginCell;
                    }
                }
            }

            isMovingOnStaris = false;
            if (Grid.IsValidCell(recoveryCell))
            {
                navigator.transform.SetPosition(Grid.CellToPosCCC(recoveryCell, navigator.sceneLayer));
                navigator.cachedCell = recoveryCell;
                //navigator.BoxingTrigger<int>((int)GameHashes.NavigationCellChanged, recoveryCell);
                //Debug.LogFormat("[MOD][Stairs] Recovered navigator {0} from stair intermediate cell to {1}",
                //    navigator.GetInstanceID(), recoveryCell);
            }
        }

        public bool isMovingOnStaris = false;
        public int transitionOriginCell = Grid.InvalidCell;
        public int transitionTargetCell = Grid.InvalidCell;
    }
}
