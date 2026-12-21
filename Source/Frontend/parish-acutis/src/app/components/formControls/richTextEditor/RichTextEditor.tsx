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

  // The HTML this editor last handed to the form: when the form answers with that same value the content is left alone, so the caret stays where it is and
  // keystrokes typed meanwhile are not lost (writing innerHTML on every keystroke dropped characters while typing fast).
  const lastEmittedRef = useRef<string | null>(null);

  const emitChange = useCallback(() => {
    const raw = editorRef.current?.innerHTML ?? "";
    const html = sanitizeHtml(raw);
    lastEmittedRef.current = html;
    if (!isControlled) {setUncontrolledHtml(html);}
    emitHtml(html);
    refreshToolbar();
  }, [isControlled, emitHtml, refreshToolbar]);

  // The text limit: typing stops at `maxLength`, and a paste keeps only what fits (as plain text when it had to be cut). Counted like the counter: the text
  // without the tags. A text already over the limit (an older record) can still be shortened.
  useEffect(() => {
    const editor = editorRef.current;
    if (!editor || maxLength === undefined) {return undefined;}
    const room = () => {
      const selection = window.getSelection();
      const selected = selection && selection.rangeCount > 0 && editor.contains(selection.anchorNode) ? selection.toString().length : 0;
      return maxLength - ((editor.textContent?.length ?? 0) - selected);
    };
    const onBeforeInput = (event: InputEvent) => {
      if (!event.inputType.startsWith("insert") || event.inputType === "insertFromPaste") {return;}
      const added = event.inputType === "insertParagraph" || event.inputType === "insertLineBreak" ? 0 : (event.data?.length ?? 0);
      if (added > 0 && added > room()) {event.preventDefault();}
    };
    const onPaste = (event: ClipboardEvent) => {
      const text = event.clipboardData?.getData("text/plain") ?? "";
      const left = room();
      if (text.length <= left) {return;}
      event.preventDefault();
      if (left > 0) {document.execCommand("insertText", false, text.slice(0, left));}
    };
    editor.addEventListener("beforeinput", onBeforeInput);
    editor.addEventListener("paste", onPaste);
    return () => {
      editor.removeEventListener("beforeinput", onBeforeInput);
      editor.removeEventListener("paste", onPaste);
    };
  }, [maxLength]);

  useEffect(() => {
    const onSelectionChange = () => { refreshToolbar(); };
    document.addEventListener("selectionchange", onSelectionChange);
    return () =>
      { document.removeEventListener("selectionchange", onSelectionChange); };
  }, [refreshToolbar]);

  useEffect(() => {
    if (!isControlled || !editorRef.current) {return;}
    if (value === lastEmittedRef.current) {return;}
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

      {/* One line stays free for the message, so the fields and buttons below do not move when an error appears. */}
      <div className={cn(!hideLabel && "min-h-5")}>
        {error ? <p className="text-xs text-danger-600 dark:text-danger-400">{error}</p> : null}
      </div>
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
