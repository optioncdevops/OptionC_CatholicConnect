import { Plus, Trash2, X } from '@app/components/icons/fontAwesome'
import { useFieldArray, useWatch, type Control } from 'react-hook-form'
import { FormGrid } from '@app/components/form'
import { FormSelect, FormTextField } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, IconButton, SecondaryCard } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type { SurveyFormValues } from '../../types/Survey.types'
import { QUESTION_TYPE_OPTIONS, optionLabel, questionLabel } from '../../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS, canAddOption, canRemoveOption, isChoiceType } from '../../validators/Survey.validator'

interface SurveyQuestionEditorProps {
  control: Control<SurveyFormValues>
  /** The position of the question in the form. */
  index: number
  /** The stable key of the row (`Question12` saved, `New1` added), used for the control ids. */
  rowKey: string
  /** True when donors answered the saved question: a change keeps the old answers under the old question. */
  hasAnswers: boolean
  canWrite: boolean
  /** False for the last remaining question (a survey keeps at least one). */
  canRemove: boolean
  /** The error of the option count of a choice question. */
  optionsError?: string
  onRemove: (index: number) => void
}

/** The note under a question donors answered (legacy versioning: a changed answered question is saved as a new one). */
const ANSWERED_HINT = 'Donors answered this question; changing it keeps their earlier answers under the old question.'

/**
 * One question of the survey editor (legacy question block): the Question text, the Question Type and, for a Single or Multiple Choice, the
 * options (the first two required, up to four; Add Option, remove the third or fourth). Delete asks first; the removal applies on Save.
 */
export function SurveyQuestionEditor({ control, index, rowKey, hasAnswers, canWrite, canRemove, optionsError, onRemove }: SurveyQuestionEditorProps) {
  //#region Hooks
  const { fields, append, remove } = useFieldArray({ control, name: `questions.${index}.options` as const, keyName: 'fieldKey' })
  const questionType = toPositiveInt(useWatch({ control, name: `questions.${index}.questionType` as const }))
  //#endregion

  //#region Functions
  const isChoice = isChoiceType(questionType)
  //#endregion

  //#region Handlers
  const handleAddOption = () => { append({ optionText: '' }) }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`cardQuestion${rowKey}`}
      title={questionLabel(index)}
      actions={canWrite && canRemove
        ? <IconButton id={`ibtnDeleteQuestion${rowKey}`} label="Delete Question" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { onRemove(index) }} />
        : undefined}
    >
      <Stack gap={3}>
        <FormGrid cols={3}>
          <FormTextField
            id={`txtQuestion${rowKey}`}
            control={control}
            name={`questions.${index}.questionText`}
            label="Question"
            required
            disabled={!canWrite}
            placeholder="Enter question"
            maxLength={SURVEY_FIELD_LIMITS.question}
            hint={hasAnswers ? ANSWERED_HINT : undefined}
          />
          <FormSelect
            id={`ddlQuestionType${rowKey}`}
            control={control}
            name={`questions.${index}.questionType`}
            label="Question Type"
            required
            disabled={!canWrite}
            placeholder="Select question type"
            searchable={false}
            clearable={false}
            options={QUESTION_TYPE_OPTIONS}
          />
        </FormGrid>
        <Show when={isChoice}>
          <FormGrid cols={4}>
            {fields.map((field, optionIndex) => (
              <FormTextField
                key={field.fieldKey}
                id={`txtOption${rowKey}${String(optionIndex + 1)}`}
                control={control}
                name={`questions.${index}.options.${optionIndex}.optionText`}
                label={optionLabel(optionIndex)}
                required
                disabled={!canWrite}
                placeholder="Enter option"
                maxLength={SURVEY_FIELD_LIMITS.option}
                action={canWrite && canRemoveOption(optionIndex)
                  ? <IconButton id={`ibtnRemoveOption${rowKey}${String(optionIndex + 1)}`} label="Remove Option" size="xs" icon={<Icon as={X} />} onClick={() => { remove(optionIndex) }} />
                  : undefined}
              />
            ))}
          </FormGrid>
          <Show when={optionsError}>
            <Text id={`txtOptionsError${rowKey}`} tone="danger">{optionsError}</Text>
          </Show>
          <Show when={canWrite && canAddOption(fields.length)}>
            <Row>
              <Button id={`btnAddOption${rowKey}`} size="sm" variant="outline" startIcon={<Icon as={Plus} />} onClick={handleAddOption}>Add Option</Button>
            </Row>
          </Show>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}

