import React from "react";
import { Controller } from "react-hook-form";
import type { Control, FieldValues, Path, RegisterOptions } from "react-hook-form";
import { cn } from "@app/utilities/cn";
import { FormFieldLabel } from "./FormFieldLabel";
import {
  themeChoiceLabelDisabledClass,
  themeFieldWrapperClass,
  themeHelperClass,
  themeLabelClass,
  themeOptionalLabelSuffixClass,
  themeSwitchDisabledThumbClass,
  themeSwitchDisabledTrackClass,
} from "@designSystem/theme/styles/componentStyle";

type SwitchSize = "xs" | "sm" | "md" | "lg";

interface BaseSwitchProps {
  label: string;
  /** Optional helper / hint text shown below the switch */
  helperText?: string;
  /** Error message to show below the switch and highlight the border */
  error?: string;
  /** Whether the switch is required */
  required?: boolean;
  /** Show “(optional)” suffix when the field is not required */
  optional?: boolean;
  /** Size of the switch */
  size?: SwitchSize;
  /** Label position relative to the switch */
  labelPosition?: "left" | "right";
  /** Whether the switch is disabled */
  disabled?: boolean;
  /** Controlled value (when not using react-hook-form) */
  checked?: boolean;
  /** Default value for uncontrolled mode */
  defaultChecked?: boolean;
  /** Change handler for uncontrolled/controlled usage outside of react-hook-form */
  onCheckedChange?: (checked: boolean) => void;
  /** Additional CSS classes */
  className?: string;
  /**
   * Lays the switch out like a text field so it lines up beside inputs in a form grid: the label on top, then the switch and its helper text
   * centred in a row of the input height. Off by default (the label beside the switch, the helper text below).
   */
  fieldAligned?: boolean;
  /** Visually hide the label (it stays for a screen reader), when a column header above already names the switch (a table cell). */
  hideLabel?: boolean;
}

export interface CommonSwitchProps<
  TFieldValues extends FieldValues = FieldValues,
> extends BaseSwitchProps {
  /** react-hook-form control object for controlled forms */
  control?: Control<TFieldValues>;
  /** Field name for react-hook-form (required when control is provided) */
  name?: string;
  /** Validation rules for react-hook-form */
  rules?: RegisterOptions<TFieldValues>;
}

const switchSizeMap: Record<
  SwitchSize,
  { track: string; thumb: string; translate: string; label: string }
> = {
  xs: {
    track: "h-3.5 w-7",
    thumb: "h-3 w-3",
    translate: "translate-x-3.5",
    label: "text-[13px]",
  },
  sm: {
    track: "h-4 w-7.5",
    thumb: "h-3.5 w-3.5",
    translate: "translate-x-4",
    label: "text-[13px]",
  },
  md: {
    track: "h-5 w-9",
    thumb: "h-4 w-4",
    translate: "translate-x-5",
    label: "text-[13px]",
  },
  lg: {
    track: "h-6 w-11",
    thumb: "h-5 w-5",
    translate: "translate-x-6",
    label: "text-[13px]",
  },
};

const SwitchInner = <TFieldValues extends FieldValues = FieldValues>({
  label,
  helperText,
  error,
  required,
  optional,
  size = "md",
  labelPosition = "right",
  disabled = false,
  checked,
  defaultChecked = false,
  onCheckedChange,
  className,
  fieldAligned = false,
  hideLabel = false,
  control,
  name,
  rules,
}: CommonSwitchProps<TFieldValues>) => {
  const [internalChecked, setInternalChecked] =
    React.useState<boolean>(defaultChecked);
  const switchId = React.useMemo(
    () => name || `switch-${Math.random().toString(36).substr(2, 9)}`,
    [name],
  );

  const isChecked = checked ?? internalChecked;

  const handleChange = (
    newChecked: boolean,
    externalOnChange?: (val: boolean) => void,
  ) => {
    if (checked === undefined) {
      setInternalChecked(newChecked);
    }
    onCheckedChange?.(newChecked);
    externalOnChange?.(newChecked);
  };

  const renderSwitch = (
    fieldChecked?: boolean,
    fieldOnChange?: (val: boolean) => void,
    fieldError?: string,
  ) => {
    const currentChecked = fieldChecked ?? isChecked;
    const mergedError = fieldError ?? error;
    const isDisabled = disabled;
    const sizeConfig = switchSizeMap[size];

    const switchTrackClasses = cn(
      "relative inline-flex items-center rounded-full transition-colors duration-200 ease-in-out",
      sizeConfig.track,
      isDisabled
        ? themeSwitchDisabledTrackClass
        : currentChecked
          ? "bg-primary-600 dark:bg-primary-500"
          : "bg-border dark:bg-muted",
      isDisabled ? "cursor-not-allowed" : "cursor-pointer",
      mergedError && "border border-danger-400",
    );

    const switchThumbClasses = cn(
      "inline-block transform rounded-full transition-transform duration-200 ease-in-out",
      sizeConfig.thumb,
      isDisabled ? themeSwitchDisabledThumbClass : "bg-white",
      currentChecked ? sizeConfig.translate : "translate-x-0.5",
    );

    const containerClasses = cn("flex flex-col gap-1", className);

    const switchContainerClasses = cn(
      "flex items-center gap-2",
      labelPosition === "left" ? "flex-row" : "flex-row-reverse justify-end",
    );

    const describedBy = mergedError
      ? `${switchId}-error`
      : helperText
        ? `${switchId}-helper`
        : undefined;

    const switchControl = (
      <label
        className={cn(
          "relative inline-flex shrink-0 items-center",
          isDisabled && "cursor-not-allowed",
          !isDisabled && "cursor-pointer",
        )}
      >
        <input
          type="checkbox"
          className="sr-only peer"
          checked={currentChecked}
          onChange={(e) => { handleChange(e.target.checked, fieldOnChange); }}
          disabled={isDisabled}
          id={switchId}
          aria-invalid={!!mergedError}
          aria-describedby={describedBy}
        />
        <div className={switchTrackClasses}>
          <span className={switchThumbClasses} />
        </div>
      </label>
    );

    if (fieldAligned) {
      // The label row, then a row of the input height (h-10) with the switch and its helper text centred, so it lines up with the fields beside it.
      return (
        <div className={cn(themeFieldWrapperClass, className)}>
          <FormFieldLabel label={label} htmlFor={switchId} required={required} optional={optional} error={!!mergedError} />
          <div className="flex h-10 items-center gap-2">
            {switchControl}
            {helperText && (
              <p id={`${switchId}-helper`} className={cn(themeHelperClass, "truncate")} title={helperText}>
                {helperText}
              </p>
            )}
          </div>
          {mergedError && (
            <p id={`${switchId}-error`} className="text-xs text-danger-500" role="alert" aria-live="polite">
              {mergedError}
            </p>
          )}
        </div>
      );
    }

    return (
      <div className={containerClasses}>
        <div className={switchContainerClasses}>
          <label
            className={cn(
              themeLabelClass,
              sizeConfig.label,
              isDisabled ? themeChoiceLabelDisabledClass : "cursor-pointer",
              hideLabel && "sr-only",
            )}
            htmlFor={switchId}
          >
            {label} {required && <span className="text-danger-500">*</span>}
            {optional && !required && (
              <span className={themeOptionalLabelSuffixClass}> (optional)</span>
            )}
          </label>

          {switchControl}
        </div>

        {(helperText || mergedError) && (
          <div className="ml-0">
            {helperText && !mergedError && (
              <p id={`${switchId}-helper`} className={themeHelperClass}>
                {helperText}
              </p>
            )}
            {mergedError && (
              <p
                id={`${switchId}-error`}
                className="text-xs text-danger-500"
                role="alert"
                aria-live="polite"
              >
                {mergedError}
              </p>
            )}
          </div>
        )}
      </div>
    );
  };

  if (control && name) {
    return (
      <Controller
        control={control}
        name={name as Path<TFieldValues>}
        rules={rules}
        render={({ field, fieldState }) =>
          renderSwitch(
            field.value as boolean,
            field.onChange,
            fieldState.error?.message,
          )
        }
      />
    );
  }

  return renderSwitch(undefined, undefined, undefined);
};

export const CommonSwitch = React.memo(SwitchInner) as typeof SwitchInner;
