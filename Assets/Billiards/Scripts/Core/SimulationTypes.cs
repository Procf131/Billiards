using System;
using UnityEngine;

namespace Billiards.Core
{
    /// <summary>Everything that tunes how the balls feel. SI units.</summary>
    [Serializable]
    public struct PhysicsParams
    {
        public float Gravity;
        [Tooltip("Cloth friction while the ball skids. Turns spin into follow or draw.")]
        public float SlidingFriction;
        [Tooltip("Cloth friction while the ball rolls. Decides how far balls run.")]
        public float RollingFriction;
        [Tooltip("How fast side spin dies, in rad/s per second.")]
        public float SideSpinDecay;
        [Tooltip("Speed kept along the line of centres in a ball-ball hit.")]
        public float BallRestitution;
        [Tooltip("Speed kept into the cushion when a ball rebounds.")]
        public float CushionRestitution;
        [Tooltip("Cushion grip. Lets side spin change the rebound angle.")]
        public float CushionFriction;
        [Tooltip("Grip between two balls that rub slowly; fast rubbing grips less. Throws the object ball off the line of centres. 0 = goes exactly where it is aimed.")]
        public float BallFriction;
        [Tooltip("Degrees the cue ball leaves the aim line per unit of side spin, away from the side that was hit.")]
        public float Squirt;
        [Tooltip("Speed that goes into spin instead: at the edge of a safe hit the ball leaves at 1 / (1 + this) of the speed of a centre hit.")]
        public float SpinCost;
        [Tooltip("On: the cue ball hops at every cue angle, as in real life. Off: only when the cue is clearly raised. The challenges are built on real hops.")]
        public bool FullHops;
        [Tooltip("Below this speed a ball is considered stopped.")]
        public float StopSpeed;

        /// <summary>
        /// Pool ball defaults of the open-source simulator pooltool (objects/ball/params.py), which cites
        /// Dr. Dave Alciatore's collected measurements.
        /// </summary>
        public static PhysicsParams Default => new PhysicsParams
        {
            Gravity = 9.81f,
            SlidingFriction = 0.2f,
            RollingFriction = 0.01f,
            SideSpinDecay = 10.9f,
            BallRestitution = 0.95f,
            CushionRestitution = 0.85f,
            CushionFriction = 0.2f,
            BallFriction = 0f,
            Squirt = 0f,
            SpinCost = 0f,
            StopSpeed = 0.006f
        };

        /// <summary>
        /// Adds what makes spin hard to play in real life. Numbers from Alciatore's technical proofs: ball friction
        /// TP A.14, 2 degrees of squirt for a normal shaft TP A.19, speed lost to spin fitted to TP B.10.
        /// </summary>
        public static PhysicsParams Realistic
        {
            get
            {
                PhysicsParams p = Default;
                p.BallFriction = 0.118f;
                p.Squirt = 2f;
                p.SpinCost = 0.7f;
                return p;
            }
        }
    }

    /// <summary>
    /// State of one ball. AngularVelocity uses world axes (x, up, z) in rad/s with Unity's convention:
    /// velocity of a surface point = linear velocity + Vector3.Cross(AngularVelocity, offset from centre).
    /// </summary>
    public struct BallState
    {
        public int Id;
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector3 AngularVelocity;
        public bool InPlay;

        /// <summary>Normal, except in a match with wild balls.</summary>
        public BallKind Kind;

        /// <summary>How far the ball is above its place on the cloth, in metres. 0 unless it jumps.</summary>
        public float Height;

        /// <summary>Vertical speed in m/s, positive = up.</summary>
        public float RiseSpeed;
    }

    /// <summary>One cue stroke.</summary>
    public struct CueStrike
    {
        /// <summary>Unit direction in table space.</summary>
        public Vector2 Direction;

        /// <summary>Cue ball speed after a centre hit with a level cue, m/s. A raised cue and, in realistic play, spin make it slower.</summary>
        public float Speed;

        /// <summary>
        /// Where the tip hits, inside the unit circle: x = right english (+) / left (-),
        /// y = follow (+) / draw (-). Length 1 is the edge of a safe hit (half the ball radius off centre).
        /// </summary>
        public Vector2 TipOffset;

        /// <summary>
        /// Degrees the butt is raised above level. Together with side spin this bends the path of the cue ball
        /// (swerve, up to a masse).
        /// </summary>
        public float Elevation;
    }

    public enum SimEventType
    {
        BallHitBall,
        BallHitCushion,
        BallPocketed,

        /// <summary>A ball centre crossed HeadStringX of the table, in either direction. Some break rules need it.</summary>
        BallCrossedHeadString,

        /// <summary>A jumping ball came down on the cloth. Speed is the vertical impact speed.</summary>
        BallLanded,

        /// <summary>A ball in the air flew over another one (OtherId) without touching it.</summary>
        BallPassedOver,

        /// <summary>A ball flew over the rail. It is out of play.</summary>
        BallOffTable,

        /// <summary>
        /// The cue tip, still moving forward after the stroke, touched the cue ball a second time. Happens when an
        /// object ball is so close that the cue ball cannot get out of the way.
        /// </summary>
        CueHitAgain,

        /// <summary>The cue ball set off a bomb (BallId). Speed is that of the hit.</summary>
        BallExploded
    }

    /// <summary>Something that happened during simulation, in time order.</summary>
    public struct SimEvent
    {
        public SimEventType Type;
        public int BallId;

        /// <summary>Second ball for BallHitBall and BallPassedOver, pocket index for BallPocketed, otherwise -1.</summary>
        public int OtherId;

        /// <summary>Contact point (pocket centre for BallPocketed) in table space.</summary>
        public Vector2 Position;

        /// <summary>Impact speed along the contact normal (ball speed for BallPocketed), m/s.</summary>
        public float Speed;
    }

    public enum AimHit
    {
        Nothing,
        Ball,
        Cushion,
        Pocket
    }

    /// <summary>What the cue ball touches first along an aim line.</summary>
    public struct AimPrediction
    {
        public AimHit Hit;

        /// <summary>Ball that gets hit, or -1.</summary>
        public int BallId;

        /// <summary>Cue ball centre at the moment of contact (the "ghost ball").</summary>
        public Vector2 ContactPosition;

        /// <summary>Unit direction the object ball leaves in. Zero unless a ball is hit.</summary>
        public Vector2 ObjectDirection;

        /// <summary>Unit direction the cue ball leaves in, ignoring spin. Zero for a dead-straight hit or a pocket.</summary>
        public Vector2 CueDirection;

        /// <summary>0..1 share of the cue ball speed passed to the object ball (1 = full hit).</summary>
        public float HitFullness;
    }
}
