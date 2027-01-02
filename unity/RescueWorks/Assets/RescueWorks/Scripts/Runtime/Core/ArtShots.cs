using UnityEngine;

namespace RescueWorks
{
    /// <summary>
    /// The fixed camera poses of the art baseline (task T06). The Editor test and a browser build
    /// started with <c>?autotest=1&amp;artshots=1</c> both step through this list, so a before and an
    /// after picture are always taken from the same camera. Targets hang off the truck and the
    /// stranded car, so a small layout change does not invalidate the set.
    /// </summary>
    public static class ArtShots
    {
        public enum Subject
        {
            Truck,
            Car,
            Both,
            /// <summary>The level's parked machines.</summary>
            Parked
        }

        public struct Shot
        {
            public string name;
            /// <summary>What the pose has to show; the test checks it is on screen and not hidden by terrain.</summary>
            public Subject subject;
            /// <summary>World point the camera looks at.</summary>
            public Vector3 target;
            public float yaw, pitch, distance;
            /// <summary>The chase camera as at the start of play, instead of an orbit pose.</summary>
            public bool follow;
        }

        public static readonly Shot[] All =
        {
            new Shot { name = "01_spawn_follow", subject = Subject.Truck, follow = true },
            new Shot { name = "02_site_orbit", subject = Subject.Both, target = new Vector3(6f, -3f, -2f), yaw = 38f, pitch = 50f, distance = 34f },
            new Shot { name = "03_truck_close", subject = Subject.Truck, target = new Vector3(0.9f, 1.0f, -16f), yaw = 150f, pitch = 28f, distance = 8f },
            new Shot { name = "04_road_shadow", subject = Subject.Truck, target = new Vector3(0.4f, 0f, -15f), yaw = 95f, pitch = 32f, distance = 11f },
            new Shot { name = "05_car_cliff", subject = Subject.Car, target = new Vector3(20.5f, -9.3f, 0f), yaw = -135f, pitch = 30f, distance = 13f },
            new Shot { name = "06_ramp_debris", subject = Subject.Car, target = new Vector3(13f, -7f, 3f), yaw = -70f, pitch = 42f, distance = 24f },
            // the lay-by behind the start: the heavy 6x6 and the loader with the player's truck beside them
            new Shot { name = "07_lineup", subject = Subject.Parked, target = new Vector3(-5.4f, 1.0f, -30f), yaw = -150f, pitch = 30f, distance = 20f },
        };

        public static void Apply(ChaseCamera rig, Shot shot)
        {
            rig.FrameSecondary = false;
            if (shot.follow)
            {
                rig.CurrentMode = ChaseCamera.Mode.Follow;
            }
            else
            {
                rig.CurrentMode = ChaseCamera.Mode.Orbit;
                rig.OrbitTarget = shot.target;
                rig.OrbitYaw = shot.yaw;
                rig.OrbitPitch = shot.pitch;
                rig.OrbitDistance = shot.distance;
            }
            rig.SnapToTarget();
        }
    }
}
