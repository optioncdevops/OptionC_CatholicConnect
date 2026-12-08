import { useState, type ReactNode } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { useFieldArray, useFormState, type Control } from 'react-hook-form'
import { FormSection } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import type { FormTemplateFormValues } from '../../types/FormTemplate.types'
import { arrayErrorMessage, emptyQuestion } from '../../utils/formTemplateUtils'
import { QUESTION_HINTS, QUESTION_LIMITS } from '../../validators/FormTemplate.validator'
import { QuestionCard } from './QuestionCard'

export interface QuestionBuilderProps {
  control: Control<FormTemplateFormValues>
  /** The form is locked (an application arrived): the saved questions are read only, only optional questions can be added. */
  locked: boolean
  /** The form is being saved: the controls wait. */
  disabled: boolean
  /** Buttons at the end of the header (Load Template, Save As Template). */
  actions?: ReactNode
}

/**
 * The questions of an application form (rule JP-D20): Add Question, and per question its card (kind, text, help text, Required, options with Screen Out,
 * Move Up, Move Down, Remove). The array order is the order the seeker reads. The same builder is copied in the `jobs` module (a module never imports
 * another module, and a shared copy would change the F-15 shared code).
 */
export function QuestionBuilder({ control, locked, disabled, actions }: QuestionBuilderProps) {
  //#region Hooks
  const { fields, append, remove, move } = useFieldArray({ control, name: 'questions' })
  const { errors } = useFormState({ control })
  //#endregion

  //#region States
  const [focusIndex, setFocusIndex] = useState<number>()
  //#endregion

  //#region Functions
  const questionsError = arrayErrorMessage(errors.questions)
  //#endregion

  //#region Handlers
  const addQuestion = () => {
    setFocusIndex(fields.length)
    append(emptyQuestion(), { shouldFocus: false })
  }
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionApplicationQuestions" title="Application Questions" description={QUESTION_HINTS.questions} level="secondary" actions={actions}>
      <Show when={locked}>
        <Alert tone="warning" title="Form Locked">People have already applied with this form. Its questions stay as they are; you can add optional questions.</Alert>
      </Show>
      <Show when={fields.length > 0} fallback={<Text id="txtNoQuestions" tone="muted">No questions yet. Seekers send only the résumé and the cover letter as set above.</Text>}>
        <Stack gap={4}>
          {fields.map((field, index) => (
            <QuestionCard key={field.id} control={control} index={index} questionKey={field.questionId !== null ? String(field.questionId) : `New${String(index + 1)}`} count={fields.length} readOnly={locked && field.questionId !== null} optionalOnly={locked && field.questionId === null}
              autoFocus={index === focusIndex} disabled={disabled} onMove={move} onRemove={remove} />
          ))}
        </Stack>
      </Show>
      <Show when={questionsError}>
        <Text id="txtQuestionsError" tone="danger">{questionsError}</Text>
      </Show>
      <Row gap={2}>
        <Button id="btnAddQuestion" variant="outline" startIcon={<Icon as={Plus} />} disabled={disabled || fields.length >= QUESTION_LIMITS.questionsMax} onClick={addQuestion}>Add Question</Button>
      </Row>
    </FormSection>
  )
  //#endregion
}
