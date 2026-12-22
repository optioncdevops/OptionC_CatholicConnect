import type { ReactNode } from "react";
import { cn } from "@app/utilities/cn";
import { useFilterBarTight } from "@app/components/layout/filterBarFit";
import {
  themeFieldFeedbackErrorClass,
  themeFieldFeedbackHelperClass,
  themeFieldFeedbackSlotClass,
} from "@designSystem/theme/styles/componentStyle";

export interface FormFieldFeedbackProps {
  helperText?: ReactNode;
  error?: string;
  helperId?: string;
  errorId?: string;
  className?: string;
  helperClassName?: string;
  /** Keep one line free for the message while there is none, so the fields and buttons below do not move when an error appears (a labelled form field). */
  reserve?: boolean;
}

export function FormFieldFeedback({
  helperText,
  error,
  helperId,
  errorId,
  className,
  helperClassName,
  reserve = false,
}: FormFieldFeedbackProps) {
  const tight = useFilterBarTight();
  const hasHelper = Boolean(helperText) && !error;
  const hasError = Boolean(error);
  const hasContent = hasHelper || hasError;

  if (!hasContent && !reserve) {
    return null;
  }

  return (
    <div className={cn(themeFieldFeedbackSlotClass, reserve && (tight ? "min-h-2" : "min-h-5"), className)}>
      {hasError ? (
        <p id={errorId} className={themeFieldFeedbackErrorClass} role="alert">
          {error}
        </p>
      ) : hasHelper ? (
        <p
          id={helperId}
          className={cn(themeFieldFeedbackHelperClass, helperClassName)}
        >
          {helperText}
        </p>
      ) : null}
    </div>
  );
}
