import React from "react";
import { Controller } from "react-hook-form";
import type { Control, FieldValues, Path, RegisterOptions } from "react-hook-form";
import { cn } from "@app/utilities/cn";
import {
  themeChoiceInputCheckboxClass,
  themeChoiceInputDisabledClass,
  themeChoiceInputErrorClass,
  themeChoiceLabelDisabledClass,
  themeFieldWrapperClass,
  themeHelperClass,
  themeLabelClass,
  themeOptionalLabelSuffixClass,
} from "@designSystem/theme/styles/componentStyle";

interface BaseCheckboxProps {
  label: string;
  helperText?: string;
  error?: string;
  required?: boolean;
  optional?: boolean;
  disabled?: boolean;
  className?: string;
  /** Controlled value (when not using react-hook-form) */
  checked?: boolean;
  /** Default value for uncontrolled mode */
  defaultChecked?: boolean;
  /** Change handler for uncontrolled/controlled usage outside of react-hook-form */
  onCheckedChange?: (checked: boolean) => void;
  /** Visually hide the label (keeps it accessible via sr-only). Useful inside table cells. */
  hideLabel?: boolean;
  /** Keep invalid (red) styling but omit the error text under the control. */
  hideErrorMessage?: boolean;
}

export interface CommonCheckboxProps<
  TFieldValues extends FieldValues = FieldValues,
> extends BaseCheckboxProps {
  control?: Control<TFieldValues>;
  name?: string;
  rules?: RegisterOptions<TFieldValues>;
}

const CheckboxInner = <TFieldValues extends FieldValues = FieldValues>({
  label,
  helperText,
  error,
  required,
  optional,
  disabled = false,
  className,
  checked,
  defaultChecked = false,
  onCheckedChange,
  hideLabel = false,
  hideErrorMessage = false,
  control,
  name,
  rules,
}: CommonCheckboxProps<TFieldValues>) => {
  const [internalChecked, setInternalChecked] = React.useState(defaultChecked);
  const inputId = React.useMemo(
    () => name ?? `checkbox-${Math.random().toString(36).slice(2, 9)}`,
    [name],
  );

  const isChecked = checked ?? internalChecked;

  const handleChange = (
    next: boolean,
    externalOnChange?: (val: boolean) => void,
  ) => {
    if (checked === undefined) {
      setInternalChecked(next);
    }
    onCheckedChange?.(next);
    externalOnChange?.(next);
  };

  const renderCheckbox = (
    fieldChecked?: boolean,
    fieldOnChange?: (val: boolean) => void,
    fieldError?: string,
  ) => {
    const currentChecked = fieldChecked ?? isChecked;
    const mergedError = fieldError ?? error;

    return (
      <div
        className={cn(
          themeFieldWrapperClass,
          hideLabel && "w-auto! gap-0!",
          className,
        )}
      >
        <label
          htmlFor={inputId}
          className={cn(
            "inline-flex items-start gap-2",
            hideLabel && "items-center",
            disabled ? themeChoiceLabelDisabledClass : "cursor-pointer",
          )}
        >
          <input
            id={inputId}
            type="checkbox"
            className={cn(
              themeChoiceInputCheckboxClass,
              disabled && themeChoiceInputDisabledClass,
              !hideLabel && "mt-0.5",
              mergedError && themeChoiceInputErrorClass,
            )}
            checked={currentChecked}
            disabled={disabled}
            onChange={(e) => { handleChange(e.target.checked, fieldOnChange); }}
            aria-label={hideLabel ? label : undefined}
            aria-invalid={!!mergedError}
            aria-describedby={
              mergedError && !hideErrorMessage
                ? `${inputId}-error`
                : helperText
                  ? `${inputId}-helper`
                  : undefined
            }
          />
          <span className="flex flex-col gap-1">
            <span
              className={cn(
                themeLabelClass,
                mergedError && "text-danger-600 dark:text-danger-400",
                hideLabel && "sr-only",
              )}
            >
              {label}
              {required && <span className="text-danger-500">*</span>}
              {optional && !required && (
                <span className={themeOptionalLabelSuffixClass}>
                  {" "}
                  (optional)
                </span>
              )}
            </span>
            {helperText && !mergedError && (
              <span id={`${inputId}-helper`} className={themeHelperClass}>
                {helperText}
              </span>
            )}
          </span>
        </label>
        {mergedError && !hideErrorMessage && (
          <p
            id={`${inputId}-error`}
            className="text-xs text-danger-500"
            role="alert"
            aria-live="polite"
          >
            {mergedError}
          </p>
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
          renderCheckbox(
            field.value as boolean,
            field.onChange,
            fieldState.error?.message,
          )
        }
      />
    );
  }

  return renderCheckbox(undefined, undefined, undefined);
};

export const CommonCheckbox = React.memo(CheckboxInner) as typeof CheckboxInner;
