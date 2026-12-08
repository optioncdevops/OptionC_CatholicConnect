import { ArrowDown, ArrowUp, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useController, useFieldArray, useFormState, useWatch, type Control } from 'react-hook-form'
import { FormCheckbox, FormGrid, FormSpan, FormTextarea, FormTextField, Select } from '@app/components/formControls'
import { Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, TertiaryCard } from '@app/components/ui'
import type { FormTemplateFormValues } from '../../types/FormTemplate.types'
import { arrayErrorMessage, emptyQuestionOption, optionsForKind } from '../../utils/formTemplateUtils'
import { QUESTION_HINTS, QUESTION_KIND, QUESTION_KIND_OPTIONS, QUESTION_LIMITS, hasQuestionOptions, isChoiceKind } from '../../validators/FormTemplate.validator'

export interface QuestionCardProps {
  control: Control<FormTemplateFormValues>
  /** The place of the question in the form (0 is the first). */
  index: number
  /**
   * The part of the control ids that names the question (rule F-20): its record id when it is saved, else `New` and its place (a question not saved yet has no
   * stable identity; the react-hook-form key is random).
   */
  questionKey: string
  /** The number of questions of the form (Move Down stops at the last). */
  count: number
  /** An existing question of a locked form: shown read only (it can still be moved). */
  readOnly: boolean
  /** A question added to a locked form: it must stay optional. */
  optionalOnly: boolean
  /** Focus the question text when the card appears (a question just added). */
  autoFocus: boolean
  /** The form is being saved: the controls wait. */
  disabled: boolean
  onMove: (from: number, to: number) => void
  onRemove: (index: number) => void
}

/**
 * One question of the builder: Kind, Question, Help Text, Required, and for Yes / No (the fixed answers Yes and No) and the choice kinds (the poster's options,
 * added and removed) the Screen Out tick of each answer. Changing the kind sets the options the new kind needs.
 */
export function QuestionCard({ control, index, questionKey, count, readOnly, optionalOnly, autoFocus, disabled, onMove, onRemove }: QuestionCardProps) {
  //#region Hooks
  const kind = useController({ control, name: `questions.${index}.kind` })
  const { fields, append, remove, replace } = useFieldArray({ control, name: `questions.${index}.options` })
  const options = useWatch({ control, name: `questions.${index}.options` })
  const { errors } = useFormState({ control })
  //#endregion

  //#region Functions
  const number = String(index + 1)
  const key = questionKey
  const locked = readOnly || disabled
  const choice = isChoiceKind(kind.field.value)
  const optionsError = arrayErrorMessage(errors.questions?.[index]?.options)
  //#endregion

  //#region Handlers
  const changeKind = (next: string | null) => {
    const value = next ?? ''
    const previous = kind.field.value
    kind.field.onChange(value)
    replace(optionsForKind(value, previous, options))
  }
  //#endregion

  //#region Render
  return (
    <TertiaryCard
      id={`cardQuestion${key}`}
      title={`Question ${number}`}
      actions={
        <Row gap={1}>
          <Show when={readOnly}>
            <Badge tone="warning">Locked</Badge>
          </Show>
          <IconButton id={`ibtnMoveQuestion${key}Up`} label="Move Up" size="sm" icon={<Icon as={ArrowUp} />} disabled={disabled || index === 0} onClick={() => { onMove(index, index - 1) }} />
          <IconButton id={`ibtnMoveQuestion${key}Down`} label="Move Down" size="sm" icon={<Icon as={ArrowDown} />} disabled={disabled || index === count - 1} onClick={() => { onMove(index, index + 1) }} />
          <IconButton id={`ibtnRemoveQuestion${key}`} label="Remove Question" size="sm" tone="danger" icon={<Icon as={Trash2} />} disabled={locked} onClick={() => { onRemove(index) }} />
        </Row>
      }
    >
      <Stack gap={4}>
        <FormGrid cols={2}>
          <Select
            id={`ddlQuestion${key}Kind`}
            label="Kind"
            required
            placeholder="Select kind"
            options={QUESTION_KIND_OPTIONS}
            value={kind.field.value}
            onChange={changeKind}
            searchable={false}
            clearable={false}
            disabled={locked}
            error={kind.fieldState.error?.message}
          />
          <FormCheckbox control={control} id={`chkQuestion${key}Required`} name={`questions.${index}.isRequired`} label="Required" fieldAligned disabled={locked || optionalOnly} />
          <FormSpan>
            <FormTextField control={control} id={`txtQuestion${key}Text`} name={`questions.${index}.text`} label="Question" hint={QUESTION_HINTS.text} required autoFocus={autoFocus} placeholder="Enter question" maxLength={QUESTION_LIMITS.text} disabled={locked} />
          </FormSpan>
          <FormSpan>
            <FormTextarea control={control} id={`txtaQuestion${key}HelpText`} name={`questions.${index}.helpText`} label="Help Text" hint={QUESTION_HINTS.helpText} rows={2} placeholder="Enter help text" maxLength={QUESTION_LIMITS.helpText} disabled={locked} />
          </FormSpan>
        </FormGrid>
        <Show when={hasQuestionOptions(kind.field.value)}>
          <Stack gap={3}>
            <Heading level={4}>Options</Heading>
            <Text id={`txtQuestion${key}OptionsHint`} tone="muted">{kind.field.value === QUESTION_KIND.yesNo ? QUESTION_HINTS.yesNo : QUESTION_HINTS.options}</Text>
            {fields.map((field, optionIndex) => {
              // The record id of a saved option, else `New` and its place (as the question's key).
              const optionNumber = String(optionIndex + 1)
              const optionKey = field.optionId !== null ? String(field.optionId) : `New${optionNumber}`
              return (
                <FormGrid key={field.id} cols={2}>
                  <Show when={choice} fallback={<Text id={`txtQuestion${key}Option${optionKey}`} weight="medium">{field.text}</Text>}>
                    <FormTextField
                      control={control}
                      id={`txtQuestion${key}Option${optionKey}`}
                      name={`questions.${index}.options.${optionIndex}.text`}
                      label={`Option ${optionNumber}`}
                      required
                      placeholder="Enter option"
                      maxLength={QUESTION_LIMITS.option}
                      disabled={locked}
                    />
                  </Show>
                  <Row gap={2}>
                    <FormCheckbox control={control} id={`chkQuestion${key}Option${optionKey}ScreenOut`} name={`questions.${index}.options.${optionIndex}.isScreenOut`} label="Screen Out" fieldAligned={choice} disabled={locked} />
                    <Show when={choice}>
                      <IconButton
                        id={`ibtnRemoveQuestion${key}Option${optionKey}`}
                        label="Remove Option"
                        size="sm"
                        tone="danger"
                        icon={<Icon as={Trash2} />}
                        disabled={locked || fields.length <= QUESTION_LIMITS.optionsMin}
                        onClick={() => { remove(optionIndex) }}
                      />
                    </Show>
                  </Row>
                </FormGrid>
              )
            })}
            <Show when={optionsError}>
              <Text id={`txtQuestion${key}OptionsError`} tone="danger">{optionsError}</Text>
            </Show>
            <Show when={choice}>
              <Row gap={2}>
                <Button id={`btnAddQuestion${key}Option`} variant="outline" size="sm" startIcon={<Icon as={Plus} />} disabled={locked || fields.length >= QUESTION_LIMITS.optionsMax} onClick={() => { append(emptyQuestionOption()) }}>
                  Add Option
                </Button>
              </Row>
            </Show>
          </Stack>
        </Show>
      </Stack>
    </TertiaryCard>
  )
  //#endregion
}
