import { useRef } from 'react'
import { Paperclip } from '@app/components/icons/fontAwesome'
import { Button } from './Button'
import { Icon } from './Icon'

/** An icon button that opens the file chooser and hands the chosen files back (an attach button beside a message box). */
export function FilePickerButton({ id, label = 'Attach Files', multiple = true, accept, disabled, onPick }: {
  id: string
  label?: string
  multiple?: boolean
  accept?: string
  disabled?: boolean
  onPick: (files: File[]) => void
}) {
  const input = useRef<HTMLInputElement>(null)
  return (
    <>
      <Button id={id} variant="secondary" aria-label={label} title={label} disabled={disabled} startIcon={<Icon as={Paperclip} />} onClick={() => input.current?.click()} />
      <input
        ref={input}
        id={`${id}Input`}
        type="file"
        multiple={multiple}
        accept={accept}
        hidden
        onChange={(e) => { onPick(Array.from(e.target.files ?? [])); e.target.value = '' }}
      />
    </>
  )
}
