using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YasudaHaruto.WallRoom
{
    public sealed class WallRoomBranch : GimmickSpline
    {
        [Serializable]
        private class Route
        {
            public Vector3 m_position;
            public SplineController2 m_toSpline;
            public GimmickAnimPlayer m_openDoors;
            public Transform m_hinge;
            public TargetableObject m_target;
            public Transform[] m_objects;
        }

        [SerializeField] private CartController m_cart;
        [SerializeField] private Transform m_rooms;
        [SerializeField] private GimmickSplineStop m_stop;
        [SerializeField] private GimmickSplineSwitchPoint m_switchPoint;
        [SerializeField] private Route[] m_routes;
        private bool m_selected;
        private bool m_atBranch;

        private void Update()
        {
            if (m_cart.CurrentSpline != Spline)
            {
                if (m_atBranch) SetDoorTargets(false);
                m_atBranch = false;
                return;
            }

            BeginVisit();
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) SetRoute(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) SetRoute(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) SetRoute(2);
        }

        private void BeginVisit()
        {
            if (m_atBranch) return;
            m_atBranch = true;
            m_selected = false;
            SetDoorTargets(true);
            m_switchPoint.TargetSplineController = null;
            foreach (var route in m_routes)
                foreach (var item in route.m_objects)
                    item.gameObject.SetActive(false);
        }

        private void SetDoorTargets(bool available)
        {
            foreach (var route in m_routes)
                route.m_target.SetTargetable(available);
        }

        public void SetRoute(int index)
        {
            if (m_cart.CurrentSpline != Spline || index < 0 || index >= m_routes.Length) return;
            BeginVisit();
            if (m_selected) return;
            m_selected = true;
            SetDoorTargets(false);
            var route = m_routes[index];
            m_rooms.position = route.m_position;
            foreach (var item in route.m_objects)
                item.gameObject.SetActive(true);
            m_switchPoint.TargetSplineController = route.m_toSpline;
            StartCoroutine(OpenAndDepart(route));
        }

        private IEnumerator OpenAndDepart(Route route)
        {
            Quaternion closed = route.m_hinge.localRotation;
            route.m_openDoors.Play();
            // 選択が停車より早い場合も、停止ギミックがワゴンを受け取ってから再発進する。
            bool opened = false;
            while (m_cart.CurrentSpline == Spline)
            {
                opened |= Quaternion.Angle(closed, route.m_hinge.localRotation) >= 80f;
                if (opened && Mathf.Approximately(m_cart.Speed, 0f))
                {
                    m_stop.Move();
                    yield break;
                }
                yield return null;
            }
        }
    }
}
