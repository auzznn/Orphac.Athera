import { useId } from "react";

const TRAILS = Array.from({ length: 24 }, (_, i) => ({
  d: `M-20 ${190 + 6.25 * i} C${180 + 5 * i} ${-70 + 15 * i} ${355 - 5.25 * i} ${447 - 11.25 * i} 640 ${90 + 6.5 * i}`,
  opacity: (i % 2 === 0 ? 0.12 : 0.288) + (i % 10) * 0.012,
}));

export function StarSky({ className = "" }: { className?: string }) {
  const patternId = `star-dots-${useId().replace(/:/g, "")}`;
  return (
    <svg className={`star-sky ${className}`} aria-hidden="true" focusable="false">
      <defs>
        <pattern id={patternId} width="193" height="107" patternUnits="userSpaceOnUse" fill="currentColor">
          <circle cx="18" cy="38" r=".7" opacity=".45" />
          <circle cx="138" cy="13" r="1" opacity=".6" />
          <circle cx="72" cy="91" r=".65" opacity=".7" />
          <circle cx="173" cy="66" r=".5" opacity=".45" />
        </pattern>
      </defs>
      <rect className="star-dots" width="100%" height="100%" fill={`url(#${patternId})`} />
    </svg>
  );
}

let seed = 7;
const rand = () => ((seed = (seed * 16807) % 2147483647) - 1) / 2147483646;
const DRIFTERS = Array.from({ length: 30 }, (_, i) => {
  const near = i % 3 === 0;
  const duration = near ? 120 + rand() * 30 : 220 + rand() * 60;
  return {
    top: `${(rand() * 96 + 2).toFixed(1)}%`,
    size: near ? 6 : 4,
    starlight: i % 7 === 0,
    duration: `${duration.toFixed(0)}s`,
    delay: `-${(rand() * duration).toFixed(0)}s`,
  };
});

export function StarDrift({ className = "" }: { className?: string }) {
  return (
    <div className={`star-drift ${className}`} aria-hidden="true">
      {DRIFTERS.map((star, i) => (
        <span
          key={i}
          className={star.starlight ? "star-drifter text-starlight" : "star-drifter text-canvas"}
          style={{
            top: star.top,
            width: star.size,
            height: star.size,
            animationDuration: star.duration,
            animationDelay: star.delay,
          }}
        />
      ))}
    </div>
  );
}

export function StarTrails({ className = "" }: { className?: string }) {
  return (
    <svg
      className={`star-trails ${className}`}
      viewBox="0 0 600 360"
      preserveAspectRatio="none"
      fill="none"
      aria-hidden="true"
      focusable="false"
    >
      {TRAILS.map((trail) => (
        <path
          key={trail.d}
          d={trail.d}
          vectorEffect="non-scaling-stroke"
          stroke="currentColor"
          opacity={trail.opacity}
        />
      ))}
    </svg>
  );
}

export function AtheraLockupOnNight({ className = "" }: { className?: string }) {
  return (
    // eslint-disable-next-line @next/next/no-img-element
    <img src="/brand/athera-lockup-night.svg" alt="Athera" width={132} height={28} className={className} />
  );
}
