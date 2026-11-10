import { Text } from '@app/components/layout/primitives'

export interface FormRequiredNoteProps {
  /** Id of the note (`txtRequiredNote`). */
  id?: string
}

/** The one line a form shows to say what the asterisk on a label means. */
export function FormRequiredNote({ id }: FormRequiredNoteProps) {
  return <Text id={id} size="xs" tone="subtle">* Indicates A Required Field</Text>
}
