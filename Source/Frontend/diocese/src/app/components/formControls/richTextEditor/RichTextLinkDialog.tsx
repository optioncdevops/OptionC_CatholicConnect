import { useEffect, useState } from "react";
import { Link, Link2Off, X } from "@app/components/icons/fontAwesome";
import { Button, Icon, Modal } from "@app/components/ui";
import { InputField } from "../InputField";
import { sanitizeRichTextUrl } from "./richTextEditor.utils";

/** The text the link dialog shows under the URL when the address cannot be used (the same schemes the server keeps: http, https, mailto, tel). */
export const RICH_TEXT_LINK_INVALID_MESSAGE = "Enter A Web Address (https://...), An Email (mailto:...) Or A Phone (tel:...).";

export interface RichTextLinkDialogProps {
  /** Id of the dialog; the fields and buttons derive their ids from it. */
  id: string;
  open: boolean;
  /** The selected text (or the text of the link being edited). */
  initialText: string;
  /** The address of the link being edited; empty for a new link. */
  initialUrl: string;
  /** True when the selection is inside a link: Remove Link is offered. */
  editing: boolean;
  /** Called with the text to show and the checked, safe address. */
  onApply: (text: string, url: string) => void;
  onRemove: () => void;
  onClose: () => void;
}

/** Insert Link: the link text and the address, checked before it is applied (no `javascript:` or `data:`), replacing the browser's prompt and alert boxes. */
export function RichTextLinkDialog({ id, open, initialText, initialUrl, editing, onApply, onRemove, onClose }: RichTextLinkDialogProps) {
  const [text, setText] = useState(initialText);
  const [url, setUrl] = useState(initialUrl);
  const [error, setError] = useState<string>();

  // Each opening starts from the current selection.
  useEffect(() => {
    if (!open) {return;}
    setText(initialText);
    setUrl(initialUrl);
    setError(undefined);
  }, [open, initialText, initialUrl]);

  const apply = () => {
    const safe = sanitizeRichTextUrl(url);
    if (!safe) {
      setError(RICH_TEXT_LINK_INVALID_MESSAGE);
      return;
    }
    onApply(text.trim() === "" ? safe : text, safe);
  };

  return (
    <Modal
      id={id}
      open={open}
      onClose={onClose}
      title={editing ? "Edit Link" : "Insert Link"}
      size="sm"
      footer={(
        <>
          <Button id={`btn${id}Apply`} variant="primary" startIcon={<Icon as={Link} />} onClick={apply}>{editing ? "Update Link" : "Insert Link"}</Button>
          {editing ? <Button id={`btn${id}Remove`} variant="outline" startIcon={<Icon as={Link2Off} />} onClick={onRemove}>Remove Link</Button> : null}
          <Button id={`btn${id}Cancel`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <div className="flex flex-col gap-4">
        <InputField id={`txt${id}Text`} label="Link Text" placeholder="Enter link text (the address is shown when empty)" value={text} onChange={(event) => { setText(event.target.value); }} />
        <InputField
          id={`txt${id}Url`}
          label="URL"
          required
          autoFocus
          placeholder="Enter url, for example https://example.org"
          value={url}
          error={error}
          onChange={(event) => { setUrl(event.target.value); setError(undefined); }}
          onKeyDown={(event) => { if (event.key === "Enter") {event.preventDefault(); apply();} }}
        />
      </div>
    </Modal>
  );
}
