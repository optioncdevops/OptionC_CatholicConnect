import { useCallback, useEffect, useId, useRef, useState } from "react";
import { Controller } from "react-hook-form";
import type { FieldValues, Path } from "react-hook-form";
import { cn } from "@app/utilities/cn";
import {
  FORM_CONTROL_CLASSES,
  themeFieldBorderErrorClass,
  themeFieldDisabledClass,
  themeFieldReadonlyClass,
  themeFieldWrapperClass,
  themeFormControlTextClass,
  themeHelperClass,
  themeRichTextDisabledShellClass,
} from "@designSystem/theme/styles/componentStyle";
import { FormFieldLabel } from "../FormFieldLabel";
import { CharacterCount } from "../TextareaField";
import type {
  RichTextEditorProps,
  RichTextToolbarState,
} from "./richTextEditor.types";
import { RichTextToolbar } from "./RichTextToolbar";
import {
  getPlainTextLength,
  readToolbarState,
  removeEmptyParagraphs,
  selectionIsInside,
} from "./richTextEditor.utils";
import { sanitizeHtml } from "@app/utilities/sanitizeHtml";

const DEFAULT_TOOLBAR_STATE: RichTextToolbarState = { formatBlock: "p" };

type RichTextEditorFieldProps = Omit<
  RichTextEditorProps,
  "control" | "name" | "rules"
>;

function RichTextEditorField({
  label = "Rich Text",
  value,
  defaultValue,
  onChange,
  onValueChange,
  placeholder = "Start typing here...",
  disabled = false,
  readOnly = false,
  error,
  helperText,
  hideLabel = false,
  optional,
  required,
  infoTooltip,
  maxLength,
  minHeight = 120,
  className,
  id: idProp,
}: RichTextEditorFieldProps) {
  const reactId = useId();
  const fieldId = idProp ?? `rich-text-${reactId.replace(/:/g, "")}`;
  const editorRef = useRef<HTMLDivElement>(null);
  /** The last value this editor sent out. When it comes back as `value` the editor already shows it and is not filled again, which would lose the caret and Undo. */
  const emittedHtmlRef = useRef<string | null>(null);
  const isControlled = value !== undefined;
  const [uncontrolledHtml, setUncontrolledHtml] = useState(defaultValue ?? "");
  const [toolbarState, setToolbarState] = useState<RichTextToolbarState>(
    DEFAULT_TOOLBAR_STATE,
  );

  const isEditingDisabled = disabled || readOnly;

  const emitHtml = useCallback(
    (html: string) => {
      onChange?.(html);
      onValueChange?.(html);
    },
    [onChange, onValueChange],
  );

  const refreshToolbar = useCallback(() => {
    if (!selectionIsInside(editorRef.current)) {return;}
    setToolbarState(readToolbarState());
  }, []);

  const emitChange = useCallback(() => {
    const raw = editorRef.current?.innerHTML ?? "";
    const html = removeEmptyParagraphs(sanitizeHtml(raw));
    emittedHtmlRef.current = html;
    if (!isControlled) {setUncontrolledHtml(html);}
    emitHtml(html);
    refreshToolbar();
  }, [isControlled, emitHtml, refreshToolbar]);

  useEffect(() => {
    const onSelectionChange = () => { refreshToolbar(); };
    document.addEventListener("selectionchange", onSelectionChange);
    return () =>
      { document.removeEventListener("selectionchange", onSelectionChange); };
  }, [refreshToolbar]);

  useEffect(() => {
    if (!isControlled || !editorRef.current) {return;}
    if (value === emittedHtmlRef.current) {return;}
    emittedHtmlRef.current = null;
    const safeHtml = sanitizeHtml(value ?? "");
    if (editorRef.current.innerHTML !== safeHtml) {
      editorRef.current.innerHTML = safeHtml;
    }
  }, [isControlled, value]);

  useEffect(() => {
    if (isControlled || !editorRef.current || defaultValue === undefined)
      {return;}
    editorRef.current.innerHTML = sanitizeHtml(defaultValue);
  }, [defaultValue, isControlled]);

  const htmlForCount = isControlled ? (value ?? "") : uncontrolledHtml;
  const plainLength = getPlainTextLength(htmlForCount);

  return (
    <div className={cn(themeFieldWrapperClass, className)}>
      <div className={cn(maxLength !== undefined && "flex items-start justify-between gap-3")}>
        <FormFieldLabel
          label={label}
          htmlFor={fieldId}
          required={required}
          optional={optional}
          error={!!error}
          infoTooltip={infoTooltip}
          hideLabel={hideLabel}
        />
        {maxLength !== undefined ? (
          <CharacterCount length={plainLength} maxLength={maxLength} />
        ) : null}
      </div>

      <div
        className={cn(
          "overflow-hidden rounded-lg border shadow-sm",
          FORM_CONTROL_CLASSES.defaultSurface,
          error ? themeFieldBorderErrorClass : FORM_CONTROL_CLASSES.focusWithin,
          disabled && themeRichTextDisabledShellClass,
          readOnly && !disabled && themeFieldReadonlyClass,
        )}
      >
        <RichTextToolbar
          editorRef={editorRef}
          disabled={disabled || readOnly}
          toolbarState={toolbarState}
          onAfterCommand={emitChange}
        />

        <div
          ref={editorRef}
          id={fieldId}
          role="textbox"
          aria-multiline
          aria-label={hideLabel ? label : undefined}
          aria-readonly={readOnly || undefined}
          aria-disabled={disabled || undefined}
          aria-invalid={error ? true : undefined}
          contentEditable={!isEditingDisabled}
          suppressContentEditableWarning
          data-placeholder={placeholder}
          onBeforeInput={(event) => {
            // At the limit, typed characters are refused before they reach the text (nothing typed so far is touched); a selection being replaced frees its own length.
            if (maxLength === undefined) {return;}
            const typed = event.data;
            const room = maxLength - (editorRef.current?.textContent?.length ?? 0) + (window.getSelection()?.toString().length ?? 0);
            if (typed.length > room) {
              event.preventDefault();
              if (room > 0) {document.execCommand("insertText", false, typed.slice(0, room));}
            }
          }}
          onPaste={(event) => {
            // A paste longer than the room left is cut to fit (as plain text); a paste that fits keeps its formatting.
            if (maxLength === undefined) {return;}
            const text = event.clipboardData.getData("text/plain");
            const room = maxLength - (editorRef.current?.textContent?.length ?? 0) + (window.getSelection()?.toString().length ?? 0);
            if (text.length > room) {
              event.preventDefault();
              if (room > 0) {document.execCommand("insertText", false, text.slice(0, room));}
            }
          }}
          onDrop={(event) => {
            // A drop that would pass the limit is refused.
            if (maxLength === undefined) {return;}
            const text = event.dataTransfer.getData("text/plain");
            if ((editorRef.current?.textContent?.length ?? 0) + text.length > maxLength) {event.preventDefault();}
          }}
          onInput={emitChange}
          onBlur={emitChange}
          onKeyUp={refreshToolbar}
          onMouseUp={refreshToolbar}
          style={{ minHeight }}
          className={cn(
            "rich-text-editor__content px-3 py-2 text-foreground outline-none",
            // The same content styles as RichTextView: the base reset hides list markers, link colour and quote indent, so lists, links and indent showed no change.
            "[&_a]:text-primary-600 dark:[&_a]:text-primary-300 [&_a]:underline [&_blockquote]:border-l-4 [&_blockquote]:border-line-strong [&_blockquote]:pl-3 [&_h1]:text-xl",
            "[&_h1]:font-semibold [&_h2]:text-lg [&_h2]:font-semibold [&_h3]:font-semibold [&_li]:ml-5 [&_ol]:list-decimal [&_ul]:list-disc",
            themeFormControlTextClass,
            "focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-primary-500/25",
            "empty:before:pointer-events-none empty:before:text-[13px] empty:before:text-slate-400 empty:before:content-[attr(data-placeholder)] dark:empty:before:text-slate-500",
            disabled &&
              cn(
                themeFieldDisabledClass,
                "border-0 bg-transparent shadow-none",
              ),
            readOnly && !disabled && "cursor-default bg-transparent",
          )}
        />
      </div>

      {helperText ? <p className={themeHelperClass}>{helperText}</p> : null}

      {error ? (
        <p className="text-xs text-danger-600 dark:text-danger-400">{error}</p>
      ) : null}
    </div>
  );
}

export function RichTextEditor<TFieldValues extends FieldValues = FieldValues>({
  control,
  name,
  rules,
  value,
  onChange,
  onValueChange,
  ...rest
}: RichTextEditorProps<TFieldValues>) {
  if (control && name) {
    return (
      <Controller
        control={control}
        name={name as Path<TFieldValues>}
        rules={rules}
        render={({ field }) => (
          <RichTextEditorField
            {...rest}
            value={field.value ?? ""}
            onChange={(html) => {
              field.onChange(html);
              onChange?.(html);
              onValueChange?.(html);
            }}
          />
        )}
      />
    );
  }

  return (
    <RichTextEditorField
      {...rest}
      value={value}
      onChange={onChange}
      onValueChange={onValueChange}
    />
  );
}
