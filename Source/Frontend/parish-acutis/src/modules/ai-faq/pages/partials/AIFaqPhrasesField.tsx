import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import { FormTextField } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, IconButton } from '@app/components/ui'
import type { AIFaqFormValues } from '../../types/AIFaq.types'
import { AI_FAQ_FIELD_LIMITS } from '../../validators/AIFaq.validator'

export interface AIFaqPhrasesFieldProps {
  control: Control<AIFaqFormValues>
  /** False for a person with the Read Only right: the phrasings are shown and cannot be added or removed. */
  canEdit: boolean
}

/**
 * The list of the "Other Phrasings" of the FAQ form: other ways to ask the same question, one field each (at most 20, each at most 300 characters, no duplicates: the rules are the form schema's).
 * A row has no record id, so a control id carries its position. The page puts it inside its own section.
 */
export function AIFaqPhrasesField({ control, canEdit }: AIFaqPhrasesFieldProps) {
  //#region Hooks
  const { fields, append, remove } = useFieldArray({ control, name: 'phrases' })
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      {fields.map((field, index) => (
        <FormTextField
          key={field.id}
          id={`txtAIFaqPhrase${String(index + 1)}`}
          control={control}
          name={`phrases.${index}.text`}
          label={`Phrase ${String(index + 1)}`}
          placeholder="Enter phrase"
          maxLength={AI_FAQ_FIELD_LIMITS.phrase}
          autoComplete="off"
          action={
            <Show when={canEdit}>
              <IconButton id={`ibtnRemoveAIFaqPhrase${String(index + 1)}`} label={`Remove Phrase ${String(index + 1)}`} tone="danger" size="xs" icon={<Icon as={Trash2} />} onClick={() => { remove(index) }} />
            </Show>
          }
        />
      ))}
      <Show when={canEdit}>
        <Row>
          <Button
            id="btnAddAIFaqPhrase"
            variant="outline"
            size="sm"
            startIcon={<Icon as={Plus} />}
            disabled={fields.length >= AI_FAQ_FIELD_LIMITS.phrases}
            onClick={() => { append({ text: '' }) }}
          >
            Add Phrase
          </Button>
        </Row>
      </Show>
    </Stack>
  )
  //#endregion
}
