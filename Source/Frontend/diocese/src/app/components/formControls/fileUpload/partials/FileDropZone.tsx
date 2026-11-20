import { AppIcon } from "@app/components/icons";
import {
  themeFieldDisabledSurfaceClass,
  themeFormControlTextClass,
} from "@designSystem/theme/styles/componentStyle";
import { cn } from "@app/utilities/cn";

interface FileDropZoneProps {
  id: string;
  title: string;
  description: string;
  accept?: string;
  multiple?: boolean;
  disabled?: boolean;
  compact?: boolean;
  error?: boolean;
  onClick?: () => void;
  onFiles: (files: File[]) => void;
}

export function FileDropZone({
  id,
  title,
  description,
  accept,
  multiple,
  disabled,
  compact = false,
  error = false,
  onClick,
  onFiles,
}: FileDropZoneProps) {
  return (
    <label
      htmlFor={id}
      tabIndex={disabled ? -1 : 0}
      role="button"
      aria-label={`${title}${description ? ` ${description}` : ""}`}
      onClick={() => {
        if (!disabled) {
          onClick?.();
        }
      }}
      onKeyDown={(e) => {
        if (disabled) {
          return;
        }
        if (e.key === "Enter" || e.key === " ") {
          e.preventDefault();
          onClick?.();
          document.getElementById(id)?.click();
        }
      }}
      className={cn(
        "flex w-full cursor-pointer flex-col items-center justify-center border border-dashed text-center transition-colors",
        "focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary-500/60 rounded-lg",
        compact ? "min-h-[52px] rounded-md px-3 py-2" : "rounded-lg px-4 py-6",
        disabled
          ? themeFieldDisabledSurfaceClass
          : error
            ? "border-danger-500 bg-danger-50/10 dark:bg-danger-950/20 hover:border-danger-600 hover:bg-danger-50/20"
            : "border-border bg-background-muted/30 hover:border-primary-400/70 hover:bg-background-muted/50",
      )}
    >
      <AppIcon
        name="upload"
        size={compact ? 14 : 24}
        className={cn(
          error ? "text-danger-500" : "text-foreground-muted",
          disabled && "text-slate-400 dark:text-slate-500",
          compact ? "mb-0.5" : "mb-2",
        )}
      />
      <p
        className={cn(
          "font-medium",
          error ? "text-danger-600 dark:text-danger-400" : "text-foreground",
          themeFormControlTextClass,
          compact && "leading-tight",
        )}
      >
        {title}
      </p>
      {description ? (
        <p
          className={cn(
            error ? "text-danger-500/80" : "text-foreground-muted",
            compact
              ? "mt-0.5 line-clamp-2 text-[10px] leading-tight"
              : "mt-0.5 text-xs",
          )}
        >
          {description}
        </p>
      ) : null}
      <input
        id={id}
        type="file"
        accept={accept}
        multiple={multiple}
        disabled={disabled}
        className="hidden"
        onChange={(e) => { onFiles(Array.from(e.target.files ?? [])); }}
      />
    </label>
  );
}
