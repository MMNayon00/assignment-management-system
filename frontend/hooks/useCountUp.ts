"use client";

import { useEffect, useRef, useState } from "react";

/** Decelerating curve: quick off the mark, easing into the final value. */
const easeOutCubic = (t: number) => 1 - Math.pow(1 - t, 3);

/**
 * Animates from zero up to `target` over `duration` ms, driven by
 * requestAnimationFrame so the browser paces it with its own frames.
 *
 * The count restarts whenever `target` changes, which covers both a fresh page
 * load and a dashboard reload that returns a different figure. Viewers who ask
 * their OS to reduce motion get the final number immediately — an animation
 * nobody can comfortably watch is worse than no animation.
 */
export function useCountUp(target: number, duration = 900): number {
  const [value, setValue] = useState(0);
  const frameRef = useRef<number | null>(null);

  useEffect(() => {
    if (!Number.isFinite(target)) {
      setValue(0);
      return;
    }

    const prefersReducedMotion =
      typeof window !== "undefined" &&
      window.matchMedia?.("(prefers-reduced-motion: reduce)").matches;

    if (prefersReducedMotion || target === 0 || duration <= 0) {
      setValue(target);
      return;
    }

    let start: number | null = null;

    const step = (timestamp: number) => {
      if (start === null) start = timestamp;
      const progress = Math.min((timestamp - start) / duration, 1);
      // Round rather than floor so the last frame lands exactly on the target.
      setValue(Math.round(easeOutCubic(progress) * target));
      if (progress < 1) frameRef.current = requestAnimationFrame(step);
    };

    frameRef.current = requestAnimationFrame(step);

    return () => {
      if (frameRef.current !== null) cancelAnimationFrame(frameRef.current);
    };
  }, [target, duration]);

  return value;
}
