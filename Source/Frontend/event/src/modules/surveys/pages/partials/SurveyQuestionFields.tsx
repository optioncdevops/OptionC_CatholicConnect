import { useEffect, useState } from 'react'
import { ArrowDown, ArrowUp, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, useFormState, useWatch, type Control } from 'react-hook-form'
import { FormCheckbox, FormSelect, FormTextField } from '@app/components/form'
import { FilterAction, FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, IconButton, TertiaryCard } from '@app/components/ui'
import type { SurveyFormValues } from '../../types/Survey.types'
import { SURVEY_QUESTION_TYPES, emptyOption, isChoiceType } from '../../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS } from '../../validators/Survey.validator'

export interface SurveyQuestionFieldsProps {
  control: Control<SurveyFormValues>
  /** The position of the question in the survey, from 0. */
  index: number
  /** How many questions the survey has (the last one cannot move down). */
  count: number
  /** True when the survey cannot change its questions (a response exists, or the role cannot write): every field is read only and no button shows. */
  disabled: boolean
  onMove: (from: number, to: number) => void
  onRemove: (index: number) => void
}

/**
 * One question of the survey builder: the text, the type, whether it is required and, for a choice question, its options (2 to 20, added and
 * removed here). The buttons move the question up or down and remove it; the order of the questions is the order shown to the respondent.
 * Controls are identified by the number of the question on the page (`txtQuestionText2`).
 */
export function SurveyQuestionFields({ control, index, count, disabled, onMove, onRemove }: SurveyQuestionFieldsProps) {
  //#region Hooks
  const number = String(index + 1)
  const { fields, append, remove } = useFieldArray({ control, name: `questions.${index}.options` })
  const questionType = useWatch({ control, name: `questions.${index}.questionType` })
  const { errors } = useFormState({ control, name: 'questions' })
  //#endregion

  //#region States
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Functions
  const isChoice = isChoiceType(questionType)
  const optionsError = errors.questions?.[index]?.options?.root?.message ?? errors.questions?.[index]?.options?.message
  //#endregion

  //#region Effects
  useEffect(() => {
    if (isChoice && fields.length === 0 && !disabled) append([emptyOption(), emptyOption()])
  }, [isChoice, fields.length, disabled, append])
  //#endregion

  //#region Render
  return (
    <TertiaryCard
      title={`Question ${number}`}
      actions={
        <Show when={!disabled}>
          <IconButton id={`ibtnMoveQuestionUp${number}`} label="Move Question Up" size="sm" icon={<Icon as={ArrowUp} />} disabled={index === 0} onClick={() => { onMove(index, index - 1) }} />
          <IconButton id={`ibtnMoveQuestionDown${number}`} label="Move Question Down" size="sm" icon={<Icon as={ArrowDown} />} disabled={index === count - 1} onClick={() => { onMove(index, index + 1) }} />
          <IconButton id={`ibtnRemoveQuestion${number}`} label="Remove Question" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setConfirmRemove(true) }} />
        </Show>
      }
    >
      <Stack gap={3}>
        <FilterBar cols={3}>
          <FormTextField control={control} id={`txtQuestionText${number}`} name={`questions.${index}.text`} label="Question Text" required placeholder="Enter question text" maxLength={SURVEY_FIELD_LIMITS.questionText} disabled={disabled} autoComplete="off" />
          <FormSelect control={control} id={`ddlQuestionType${number}`} name={`questions.${index}.questionType`} label="Question Type" required clearable={false} searchable={false} placeholder="Select question type" options={[...SURVEY_QUESTION_TYPES]} disabled={disabled} />
          <FilterAction>
            <FormCheckbox control={control} id={`chkQuestionRequired${number}`} name={`questions.${index}.isRequired`} label="Required" disabled={disabled} />
          </FilterAction>
        </FilterBar>
        <Show when={isChoice}>
          <Stack gap={3}>
            <Text weight="medium">Options</Text>
            {fields.map((field, optionIndex) => (
              <Row key={field.id} gap={2} align="end">
                <FormTextField
                  control={control}
                  id={`txtQuestion${number}Option${String(optionIndex + 1)}`}
                  name={`questions.${index}.options.${optionIndex}.text`}
                  label={`Option ${String(optionIndex + 1)}`}
                  required
                  placeholder="Enter option text"
                  maxLength={SURVEY_FIELD_LIMITS.optionText}
                  disabled={disabled}
                  autoComplete="off"
                />
                <Show when={!disabled}>
                  <FilterAction>
                  <IconButton id={`ibtnRemoveQuestion${number}Option${String(optionIndex + 1)}`} label="Remove Option" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { remove(optionIndex) }} />
                  </FilterAction>
                </Show>
              </Row>
            ))}
            <Show when={optionsError}>
              <Text tone="danger" size="xs">{optionsError}</Text>
            </Show>
            <Show when={!disabled && fields.length < SURVEY_FIELD_LIMITS.optionsMax}>
              <Row>
                <Button id={`btnAddQuestion${number}Option`} variant="outline" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { append(emptyOption()) }}>Add Option</Button>
              </Row>
            </Show>
          </Stack>
        </Show>
      </Stack>
      <ConfirmDialog
        id={`dlgRemoveQuestion${number}`}
        open={confirmRemove}
        title="Remove Question"
        message="Are you sure to remove this Question and its options from the survey?"
        recordName={`Question ${number}`}
        confirmLabel="Remove"
        tone="danger"
        onConfirm={() => { setConfirmRemove(false); onRemove(index) }}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </TertiaryCard>
  )
  //#endregion
}
