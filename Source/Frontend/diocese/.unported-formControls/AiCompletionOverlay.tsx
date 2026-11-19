import React from "react";
import { cn } from "@app/utilities/cn";
import { AppIcon } from "@app/components/icons";
import { Tooltip } from "@app/components/tooltips/Tooltip";

// ─── AI Agent mascot trigger icon ────────────────────────────────────────────

/** AI Sparkles trigger icon — multi-star purple & blue gradient matching AI design system. */
const AiAgentIcon = ({ className, size = 22 }: { className?: string; size?: number }) => {
  const uid = React.useId().replace(/:/g, "");
  const mainGradId = `sparkle-main-${uid}`;
  const blueGradId = `sparkle-blue-${uid}`;
  const purpleGradId = `sparkle-purple-${uid}`;

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      className={cn("shrink-0 object-contain drop-shadow-sm", className)}
      aria-hidden="true"
    >
      <defs>
        {/* Main Star: Purple/Magenta Gradient */}
        <linearGradient id={mainGradId} x1="1.5" y1="5.5" x2="17.5" y2="21.5" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#D8B4FE" />
          <stop offset="35%" stopColor="#C084FC" />
          <stop offset="70%" stopColor="#9333EA" />
          <stop offset="100%" stopColor="#7E22CE" />
        </linearGradient>

        {/* Top-Right Star: Sky Blue / Cyan Gradient */}
        <linearGradient id={blueGradId} x1="12" y1="1" x2="21" y2="10" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#38BDF8" />
          <stop offset="50%" stopColor="#0284C7" />
          <stop offset="100%" stopColor="#2563EB" />
        </linearGradient>

        {/* Bottom-Right Star: Deep Purple Gradient */}
        <linearGradient id={purpleGradId} x1="14.5" y1="14" x2="20.5" y2="20" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#A855F7" />
          <stop offset="100%" stopColor="#6B21A8" />
        </linearGradient>
      </defs>

      {/* Main Large Star (bottom-left) */}
      <path
        d="M 9.5 5.5 Q 9.5 13.5 17.5 13.5 Q 9.5 13.5 9.5 21.5 Q 9.5 13.5 1.5 13.5 Q 9.5 13.5 9.5 5.5 Z"
        fill={`url(#${mainGradId})`}
      />

      {/* Medium Star (top-right) */}
      <path
        d="M 16.5 1 Q 16.5 5.5 21 5.5 Q 16.5 5.5 16.5 10 Q 16.5 5.5 12 5.5 Q 16.5 5.5 16.5 1 Z"
        fill={`url(#${blueGradId})`}
      />

      {/* Small Star (bottom-right) */}
      <path
        d="M 17.5 14 Q 17.5 17 20.5 17 Q 17.5 17 17.5 20 Q 17.5 17 14.5 17 Q 17.5 17 17.5 14 Z"
        fill={`url(#${purpleGradId})`}
      />
    </svg>
  );
};

// ─── Props ───────────────────────────────────────────────────────────────────

export interface AiCompletionOverlayProps {
  /** Trigger AI generation. */
  onGenerate: () => void;
  /** Undo last change. */
  onUndo: () => void;
  /** Redo last undone change. */
  onRedo: () => void;
  /** Whether undo is available. */
  canUndo: boolean;
  /** Whether redo is available. */
  canRedo: boolean;
  /** AI is currently generating. */
  isLoading: boolean;
  /** AI has errored — show error tint on sparkle. */
  hasError?: boolean;
  /** AI has run at least once — show undo/redo buttons. */
  isAiActive: boolean;
  /** Whether the field currently has typed text. */
  hasValue?: boolean;
  /** Optionally shift the overlay inward if a password/end-icon is present. */
  rightOffset?: string;
  /** Size of the AI mascot icon in px. Defaults to 22 (input); pass 20 for textarea. */
  iconSize?: number;
}

// ─── Ghost button ─────────────────────────────────────────────────────────────

const GhostBtn = ({
  onClick,
  disabled,
  tooltip,
  children,
  className,
  id,
}: {
  onClick: () => void;
  disabled?: boolean;
  tooltip: string;
  children: React.ReactNode;
  className?: string;
  id?: string;
}) => (
  <Tooltip content={tooltip} side="top">
    <button
      id={id}
      type="button"
      disabled={disabled}
      onClick={(e) => {
        e.preventDefault();
        e.stopPropagation();
        onClick();
      }}
      className={cn(
        "flex items-center justify-center rounded p-0.5 transition-all duration-150 font-semibold",
        "text-foreground-muted/85 hover:text-primary-600 dark:text-foreground-muted/85 dark:hover:text-primary-400",
        "focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-primary-500/50",
        "disabled:pointer-events-none disabled:opacity-25",
        className,
      )}
      aria-label={tooltip}
      tabIndex={-1}
    >
      {children}
    </button>
  </Tooltip>
);

// ─── Component ───────────────────────────────────────────────────────────────

/**
 * Ghost overlay rendered on the right of an input or textarea, vertically centered.
 *
 * States
 * ──────
 * • Idle: sparkles button is visible whenever this overlay is mounted.
 * • Loading: spinner replaces sparkles; undo/redo dimmed.
 * • Post-generation (`isAiActive`): sparkles + undo + redo appear.
 *
 * The parent container must have `position: relative` for correct placement.
 */
export const AiCompletionOverlay: React.FC<AiCompletionOverlayProps> = ({
  onGenerate,
  onUndo,
  onRedo,
  canUndo,
  canRedo,
  isLoading,
  hasError = false,
  isAiActive,
  hasValue = false,
  rightOffset = "right-2",
  iconSize = 22,
}) => {
  return (
    // pointer-events-none on wrapper so the field stays selectable;
    // each button has pointer-events-auto via GhostBtn.
    // inset-y-0 + flex center avoids transform clipping inside table cells.
    <div
      className={cn(
        "pointer-events-none absolute inset-y-0 z-10 flex items-center gap-1",
        rightOffset,
      )}
      aria-hidden="true"
    >
      {/* Undo — only after AI has run */}
      {isAiActive && (
        <span className="pointer-events-auto">
          <GhostBtn
            id="ai-completion-undo"
            onClick={onUndo}
            disabled={!canUndo || isLoading}
            tooltip="Undo"
          >
            <AppIcon name="undo2" size="sm" decorative className="font-bold stroke-[2.25]" />
          </GhostBtn>
        </span>
      )}

      {/* Redo — only after AI has run */}
      {isAiActive && (
        <span className="pointer-events-auto">
          <GhostBtn
            id="ai-completion-redo"
            onClick={onRedo}
            disabled={!canRedo || isLoading}
            tooltip="Redo"
          >
            <AppIcon name="redo2" size="sm" decorative className="font-bold stroke-[2.25]" />
          </GhostBtn>
        </span>
      )}

      {/* Sparkles trigger — visible whenever AI completion is enabled on the field */}
      <span className="pointer-events-auto">
        <GhostBtn
          id="ai-completion-trigger"
          onClick={onGenerate}
          disabled={isLoading || (!hasValue && !isAiActive && !hasError)}
          tooltip={
            hasError
              ? "Refine with AI — click to retry"
              : hasValue || isAiActive
                ? "Refine with AI"
                : "Enter text to refine with AI"
          }
          className={cn(
            hasError && "!text-danger-500 hover:!text-danger-600",
            !hasValue && !isAiActive && !hasError && !isLoading && "opacity-60",
          )}
        >
          {isLoading ? (
            <AppIcon
              name="loader2"
              size="sm"
              decorative
              className="animate-spin font-bold"
            />
          ) : hasError ? (
            <AppIcon
              name="sparkles"
              size="sm"
              decorative
              className="font-bold stroke-[2.25]"
            />
          ) : (
            <AiAgentIcon size={iconSize} className="transition-transform duration-150 hover:scale-110" />
          )}
        </GhostBtn>
      </span>
    </div>
  );
};
