import type { RichTextFormatBlock, RichTextToolbarState } from "./richTextEditor.types";

export function focusEditor(editor: HTMLElement | null): void {
  editor?.focus();
}

/** Puts the caret or selection back inside the editor (a toolbar control, a prompt or the colour picker may have taken it away). */
export function restoreEditorSelection(
  editor: HTMLElement | null,
  range?: Range | null,
): void {
  if (!editor) {return;}
  const inside = selectionIsInside(editor);
  focusEditor(editor);
  if (inside || !range) {return;}
  const selection = window.getSelection();
  if (!selection) {return;}
  selection.removeAllRanges();
  selection.addRange(range);
}

export function runEditorCommand(
  editor: HTMLElement | null,
  command: string,
  value?: string,
  range?: Range | null,
  styleWithCss = false,
): boolean {
  restoreEditorSelection(editor, range);
  try {
    // The colour is written as a style (`<span style="color: ...">`), which the sanitizer keeps; the default `<font color>` it would unwrap.
    if (styleWithCss) {document.execCommand("styleWithCSS", false, "true");}
    const done = document.execCommand(command, false, value);
    if (styleWithCss) {document.execCommand("styleWithCSS", false, "false");}
    return done;
  } catch {
    return false;
  }
}

const escapeHtml = (text: string): string =>
  text.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");

/** The link the caret or the selection is in, if any. */
function enclosingLink(editor: HTMLElement | null): HTMLAnchorElement | null {
  const node = window.getSelection()?.anchorNode;
  const element = node instanceof Element ? node : (node?.parentElement ?? null);
  const link = element?.closest("a") ?? null;
  return link && editor?.contains(link) ? (link as HTMLAnchorElement) : null;
}

/** Removes the link at the caret or in the selection (a caret alone removes the whole link). */
export function removeLink(editor: HTMLElement | null, range?: Range | null): void {
  restoreEditorSelection(editor, range);
  const selection = window.getSelection();
  const link = enclosingLink(editor);
  if (link && selection?.isCollapsed) {selection.selectAllChildren(link);}
  runEditorCommand(editor, "unlink");
}

export function sanitizeRichTextUrl(url: string): string | null {
  const trimmed = url.trim();
  if (!trimmed) {return null;}
  if (/^\s*javascript:/i.test(trimmed) || /^\s*data:/i.test(trimmed)) {return null;}
  if (/^(https?:\/\/|mailto:|tel:)/i.test(trimmed)) {return trimmed;}
  if (!/^[a-z][a-z0-9+.-]*:/i.test(trimmed)) {
    return `https://${trimmed}`;
  }
  return null;
}

export function applyLink(editor: HTMLElement | null, range?: Range | null): void {
  restoreEditorSelection(editor, range);
  const existing = document.queryCommandValue("createLink");
  const initial =
    typeof existing === "string" && existing && existing !== "false"
      ? existing
      : "https://";
  const input = window.prompt("Enter URL", initial);
  if (input === null) {return;}
  const safe = sanitizeRichTextUrl(input);
  if (!safe) {
    window.alert("Invalid URL. Use http, https, mailto, or tel.");
    return;
  }
  // The prompt took the focus: the selection comes back before the link is made. A caret with nothing selected inserts the address as the link text.
  restoreEditorSelection(editor, range);
  if (window.getSelection()?.isCollapsed) {
    runEditorCommand(editor, "insertHTML", `<a href="${escapeHtml(safe)}">${escapeHtml(safe)}</a>`);
    return;
  }
  runEditorCommand(editor, "createLink", safe);
}

export function normalizeFormatBlock(value: string): RichTextFormatBlock {
  const v = (value ?? "").toLowerCase();
  if (v.includes("h1")) {return "h1";}
  if (v.includes("h2")) {return "h2";}
  if (v.includes("h3")) {return "h3";}
  if (v.includes("blockquote")) {return "blockquote";}
  return "p";
}

export function formatBlockCommandValue(block: RichTextFormatBlock): string {
  return block === "p" ? "<p>" : `<${block}>`;
}

export function readToolbarState(): RichTextToolbarState {
  const alignLeft = document.queryCommandState("justifyLeft");
  const alignCenter = document.queryCommandState("justifyCenter");
  const alignRight = document.queryCommandState("justifyRight");
  const alignJustify = document.queryCommandState("justifyFull");

  return {
    formatBlock: normalizeFormatBlock(
      document.queryCommandValue("formatBlock"),
    ),
    bold: document.queryCommandState("bold"),
    italic: document.queryCommandState("italic"),
    underline: document.queryCommandState("underline"),
    strike: document.queryCommandState("strikeThrough"),
    bulletList: document.queryCommandState("insertUnorderedList"),
    numberedList: document.queryCommandState("insertOrderedList"),
    alignLeft: alignLeft && !alignCenter && !alignRight && !alignJustify,
    alignCenter,
    alignRight,
    alignJustify,
  };
}

export function getPlainTextLength(html: string): number {
  const doc = new DOMParser().parseFromString(html, "text/html");
  return doc.body.textContent?.length ?? 0;
}

export function selectionIsInside(editor: HTMLElement | null): boolean {
  const selection = window.getSelection();
  if (!selection || selection.rangeCount === 0 || !editor) {return false;}
  const node = selection.anchorNode;
  return node !== null && editor.contains(node);
}
