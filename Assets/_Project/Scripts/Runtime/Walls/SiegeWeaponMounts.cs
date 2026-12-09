using System.Collections.Generic;
using UnityEngine;

namespace ProjectNeo.Walls
{
    /// <summary>
    /// 성 조각 위에 놓은 수성 무기 몸통(설치·철거·파괴·받침 따라 옮기기). <see cref="ConstructionWorld"/>가 가진다
    /// (TOOL-split-combat-siege-files에서 나눴다). 설치 규칙은 <see cref="MountLayout"/>, 바뀜 알림은 성이 보낸다.
    /// </summary>
    internal sealed class SiegeWeaponMounts
    {
        readonly Dictionary<int, PlacedSiegeWeapon> weapons = new Dictionary<int, PlacedSiegeWeapon>();
        Transform root;

        internal IReadOnlyCollection<PlacedSiegeWeapon> Weapons => weapons.Values;

        // 수성 무기는 Geometry 밖에 둔다. 길찾기 수집 대상이 아니므로 설치해도 NavMesh가 바뀌지 않는다.
        internal void CreateRoot(Transform castle)
        {
            root = new GameObject("Mounts").transform;
            root.SetParent(castle, false);
        }

        internal void Forget() => weapons.Clear();

        internal MountIssue Check(ConstructionWorld world, SiegeWeaponDefinition definition, PlacedStructure support, string mountId)
        {
            MountIssue issue = world.Mounts.Check(definition, world.IsLive(support) ? support.Placement.Id : 0, mountId);
            // 짓는 중인 조각에는 무기를 올리지 않는다(SIEGE-08).
            if (issue == MountIssue.None && support.IsUnderConstruction) return MountIssue.UnfinishedSupport;
            return issue;
        }

        internal bool TryMount(ConstructionWorld world, SiegeWeaponDefinition definition, PlacedStructure support, string mountId,
            out PlacedSiegeWeapon weapon, int rotation)
        {
            weapon = null;
            if (!world.IsLive(support) || support.IsUnderConstruction
                || !world.Mounts.TryMount(definition, support.Placement.Id, mountId, out var mount, rotation))
                return false;
            support.TryGetMountPose(mountId, out Pose pose);
            GameObject body = Object.Instantiate(definition.Prefab, root);
            body.name = definition.DisplayName + "_" + mount.Id;
            world.SetMountPose(body.transform, definition, ConstructionWorld.RotateMountPose(pose, mount.Rotation));
            weapon = body.GetComponent<PlacedSiegeWeapon>();
            weapon.Initialize(mount, support);
            weapon.HealthDepleted += world.DestroyWeapon;
            weapons.Add(mount.Id, weapon);
            return true;
        }

        /// <summary>그 무기가 지금 놓인 무기면 배치와 몸통에서 뺀다. 아니면 false.</summary>
        internal bool Remove(ConstructionWorld world, PlacedSiegeWeapon weapon, SiegeWeaponRemoval reason)
        {
            if (weapon == null || weapon.Mount == null || !weapons.TryGetValue(weapon.Mount.Id, out var known)
                || known != weapon) return false;
            world.Mounts.Remove(weapon.Mount.Id);
            Discard(world, weapon, reason);
            return true;
        }

        /// <summary>받침 조각 위 무기를 모두 뺀다(받침이 부서지거나 바꿔 끼워질 때).</summary>
        internal void RemoveSupportedBy(ConstructionWorld world, int supportId, SiegeWeaponRemoval reason)
        {
            foreach (MountedWeapon mount in world.Mounts.RemoveSupportedBy(supportId))
                Discard(world, weapons[mount.Id], reason);
        }

        /// <summary>무기를 모두 뺀다(FLOW-02 저장된 성 되살리기).</summary>
        internal void RemoveAll(ConstructionWorld world)
        {
            foreach (PlacedSiegeWeapon weapon in new List<PlacedSiegeWeapon>(weapons.Values))
            {
                world.Mounts.Remove(weapon.Mount.Id);
                Discard(world, weapon, SiegeWeaponRemoval.Dismantled);
            }
        }

        // 받침 조각 위 수성 무기를 같은 설치 지점·방향으로 새 받침 위로 옮긴다. 무기 번호(작업 주문·환불 기준)는 그대로다.
        internal void Move(ConstructionWorld world, PlacedStructure from, PlacedStructure to)
        {
            foreach (PlacedSiegeWeapon weapon in weapons.Values)
            {
                if (weapon.Support != from) continue;
                if (!world.Mounts.TryMove(weapon.Mount.Id, to.Placement.Id, out MountedWeapon moved)) continue;
                weapon.MoveTo(moved, to);
                if (to.TryGetMountPose(moved.MountId, out Pose pose))
                    world.SetMountPose(weapon.transform, weapon.Definition, ConstructionWorld.RotateMountPose(pose, moved.Rotation));
            }
        }

        /// <summary>받침 조각이 움직였으면(내려앉음) 그 위 무기 자세를 다시 맞춘다.</summary>
        internal void FollowSupport(ConstructionWorld world, PlacedStructure body)
        {
            foreach (PlacedSiegeWeapon weapon in weapons.Values)
                if (weapon.Support == body && body.TryGetMountPose(weapon.Mount.MountId, out Pose pose))
                    world.SetMountPose(weapon.transform, weapon.Definition, ConstructionWorld.RotateMountPose(pose, weapon.Mount.Rotation));
        }

        void Discard(ConstructionWorld world, PlacedSiegeWeapon weapon, SiegeWeaponRemoval reason)
        {
            weapons.Remove(weapon.Mount.Id);
            weapon.HealthDepleted -= world.DestroyWeapon;
            weapon.NotifyRemoved(reason);
            world.NotifyWeaponRemoved(weapon, reason);
            Object.Destroy(weapon.gameObject);
        }
    }
}
