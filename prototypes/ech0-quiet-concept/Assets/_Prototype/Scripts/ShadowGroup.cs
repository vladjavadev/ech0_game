// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ech0Prototype
{
    /// <summary>
    /// A small crowd of shadows that drift through the streets together. Fear is contagious inside it:
    /// when one panics, every other member gets a jolt of the same fear a moment later, so one careless
    /// shot can set off the whole group (more creatures, more Echo, much more danger).
    /// </summary>
    public class ShadowGroup
    {
        public readonly List<ShadowFigure> Members = new List<ShadowFigure>();

        /// <summary>The point the group drifts around; members wander within Tuning.ShadowGroupSpread of it.</summary>
        public Vector3 Anchor { get; private set; }

        Vector3 _anchorTarget;
        int _lastTickFrame = -1;

        // Drawn to an Echo pillar: the anchor walks a NavMesh path to a point in a ring around it.
        EchoPillar _pillar;
        Vector3[] _path = new Vector3[0];
        int _pathIndex;

        /// <summary>True while an Echo pillar pulls this group toward it.</summary>
        public bool Attracted => _pillar != null;

        public ShadowGroup(Vector3 anchor)
        {
            Anchor = anchor;
            _anchorTarget = anchor;
        }

        /// <summary>Moves the anchor slowly along the streets. Safe to call from every member: runs once a frame.</summary>
        public void Tick()
        {
            if (_lastTickFrame == Time.frameCount) return;
            _lastTickFrame = Time.frameCount;

            if (FollowPillar()) return;

            Vector3 to = _anchorTarget - Anchor;
            to.y = 0f;
            if (to.magnitude < 0.5f)
            {
                for (int i = 0; i < 12; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * Tuning.ShadowGroupRoam;
                    var candidate = new Vector3(Anchor.x + offset.x, Anchor.y, Anchor.z + offset.y);
                    if (CityLayout.IsOnStreet(candidate, 2f)) { _anchorTarget = candidate; break; }
                }
                return;
            }
            Anchor += to.normalized * Tuning.ShadowGroupDriftSpeed * Time.deltaTime;
        }

        /// <summary>
        /// Looks for an Echo pillar that reaches the group and walks the anchor to it along the streets.
        /// Returns true while the group is drawn to one (or waiting at one).
        /// </summary>
        bool FollowPillar()
        {
            var pillar = EchoPillar.Attracting(Anchor);
            if (pillar == null)
            {
                if (_pillar != null) _anchorTarget = Anchor; // let go: drift on from here
                _pillar = null;
                return false;
            }

            if (pillar != _pillar)
            {
                _pillar = pillar;
                Vector3 goal = pillar.GatherPoint();
                _path = new Vector3[0];
                _pathIndex = 0;
                var navPath = new NavMeshPath();
                if (NavMesh.SamplePosition(Anchor, out var from, 3f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(goal, out var to, 3f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, navPath)
                    && navPath.status != NavMeshPathStatus.PathInvalid)
                    _path = navPath.corners;
                else
                    _path = new[] { goal };
                Stats.Log($"Група тіней ({Members.Count}) іде до вихору Ехо");
            }

            while (_pathIndex < _path.Length)
            {
                Vector3 to = _path[_pathIndex] - Anchor;
                to.y = 0f;
                if (to.magnitude < 0.5f) { _pathIndex++; continue; }
                Anchor += to.normalized * Tuning.ShadowAttractSpeed * Time.deltaTime;
                break;
            }
            return true; // arrived: the group stays gathered while the pillar pulls
        }

        /// <summary>One member panicked: the fear spreads to the others still wandering.</summary>
        public void SpreadPanic(ShadowFigure source, FearCause cause)
        {
            int reached = 0;
            foreach (var m in Members)
            {
                if (m == source || !m.IsWandering) continue;
                m.Alarm(Tuning.ShadowGroupPanicSpread, cause, Random.Range(0.2f, 0.7f));
                reached++;
            }
            if (reached > 0) Stats.Log($"Страх перекинувся на групу тіней ({reached})");
        }

        /// <summary>
        /// Where a member that vanished may come back. Rejoins the group if part of it is still out and
        /// far enough from the player; if the whole group is gone, the group moves somewhere new first.
        /// Returns false when it should wait a little longer.
        /// </summary>
        public bool TryRejoinPoint(Vector3 playerPosition, out Vector3 point)
        {
            bool anyOut = false;
            foreach (var m in Members) if (!m.IsGone) { anyOut = true; break; }

            if (!anyOut)
            {
                for (int i = 0; i < 20; i++)
                {
                    var candidate = CityLayout.RandomStreetPoint();
                    if (Vector3.Distance(candidate, playerPosition) > 15f || i == 19)
                    {
                        Anchor = _anchorTarget = candidate;
                        _pillar = null; // a fresh start: look for pillars again from here
                        break;
                    }
                }
            }
            else if (Vector3.Distance(Anchor, playerPosition) < 15f)
            {
                point = Vector3.zero;
                return false; // the player is right by the group: do not pop up in front of them
            }

            point = PointNearAnchor();
            return true;
        }

        /// <summary>A street point near the anchor, for placing or moving a member.</summary>
        public Vector3 PointNearAnchor()
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 offset = Random.insideUnitCircle * Tuning.ShadowGroupSpread;
                var candidate = new Vector3(Anchor.x + offset.x, Anchor.y, Anchor.z + offset.y);
                if (CityLayout.IsOnStreet(candidate, 1f)) return candidate;
            }
            return Anchor;
        }
    }
}
