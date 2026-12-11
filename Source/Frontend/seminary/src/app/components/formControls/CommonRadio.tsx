import React from "react";
import { Controller } from "react-hook-form";
import type { Control, FieldValues, Path, RegisterOptions } from "react-hook-form";
import { cn } from "@app/utilities/cn";
import {
  themeChoiceInputErrorClass,
  themeChoiceInputRadioClass,
  themeChoiceInputDisabledClass,
  themeChoiceLabelDisabledClass,
  themeFieldWrapperClass,
  themeHelperClass,
  themeLabelClass,
  themeOptionalLabelSuffixClass,
} from "@designSystem/theme/styles/componentStyle";

interface BaseRadioProps {
  label: string;
  /** Value stored in the form when this radio is selected */
  radioValue: string;
  helperText?: string;
  error?: string;
  required?: boolean;
  optional?: boolean;
  disabled?: boolean;
  className?: string;
  /** Controlled value (when not using react-hook-form) */
  value?: string;
  /** Default value for uncontrolled mode */
  defaultValue?: string;
  /** Change handler for uncontrolled/controlled usage outside of react-hook-form */
  onValueChange?: (value: string) => void;
}

export interface CommonRadioProps<
  TFieldValues extends FieldValues = FieldValues,
> extends BaseRadioProps {
  control?: Control<TFieldValues>;
  name?: string;
  rules?: RegisterOptions<TFieldValues>;
}

const RadioInner = <TFieldValues extends FieldValues = FieldValues>({
  label,
  radioValue,
  helperText,
  error,
  required,
  optional,
  disabled = false,
  className,
  value,
  defaultValue,
  onValueChange,
  control,
  name,
  rules,
}: CommonRadioProps<TFieldValues>) => {
  const [internalValue, setInternalValue] = React.useState<string | undefined>(
    defaultValue,
  );
  const inputId = React.useMemo(
    () =>
      name
        ? `${name}-${radioValue}`
        : `radio-${radioValue}-${Math.random().toString(36).slice(2, 9)}`,
    [name, radioValue],
  );

  const selected = value ?? internalValue;

  const select = (next: string, externalOnChange?: (val: string) => void) => {
    if (value === undefined) {
      setInternalValue(next);
    }
    onValueChange?.(next);
    externalOnChange?.(next);
  };

  const renderRadio = (
    fieldValue?: string,
    fieldOnChange?: (val: string) => void,
    fieldError?: string,
  ) => {
    const currentSelected = fieldValue ?? selected;
    const mergedError = fieldError ?? error;
    const isChecked = currentSelected === radioValue;

    return (
      <div className={cn(themeFieldWrapperClass, className)}>
        <label
          htmlFor={inputId}
          className={cn(
            // The circle is centred on its caption (the Donor / EventGive look, 2026-12-07).
            "inline-flex items-center gap-2",
            disabled ? themeChoiceLabelDisabledClass : "cursor-pointer",
          )}
        >
          <input
            id={inputId}
            type="radio"
            name={name}
            className={cn(
              themeChoiceInputRadioClass,
              disabled && themeChoiceInputDisabledClass,
              mergedError && themeChoiceInputErrorClass,
            )}
            checked={isChecked}
            disabled={disabled}
            onChange={() => { select(radioValue, fieldOnChange); }}
            aria-invalid={!!mergedError}
            aria-describedby={
              mergedError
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
        {mergedError && (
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
          renderRadio(
            field.value as string,
            field.onChange,
            fieldState.error?.message,
          )
        }
      />
    );
  }

  return renderRadio(undefined, undefined, undefined);
};

export const CommonRadio = React.memo(RadioInner) as typeof RadioInner;
