import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { FormCheckboxGroup, FormRadioGroup, FormTextField } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useSaveDonationSurvey } from '../../hooks/useGiving'
import type { DonationSurvey, DonationSurveyFormValues } from '../../types/Giving.types'
import { emptySurveyAnswers, liveSurveyQuestions, surveyQuestionLabel, surveyQuestionOptions, toDonationSurveyInput } from '../../utils/givingUtils'
import { DONATION_SURVEY_LIMITS, DONATION_SURVEY_TYPES, donationSurveySchema } from '../../validators/Giving.validator'

interface DonationSurveyModalProps {
  survey: DonationSurvey
  onClose: () => void
}

const DIALOG_TITLE = 'Survey'

/**
 * The post-donation survey (legacy Make Donation modal "Survey"): opened when the donor closes the payment result of an event donation and the
 * event offers a survey. The survey title, then per question a text input (at most 100 characters), radios (Single Choice) or checkboxes
 * (Multiple Choice). Submit sends only the answered questions (at least one) and reports the API's message; Skip closes without answering.
 */
export function DonationSurveyModal({ survey, onClose }: DonationSurveyModalProps) {
  //#region Hooks
  const save = useSaveDonationSurvey()
  //#endregion

  //#region States
  const questions = liveSurveyQuestions(survey)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<DonationSurveyFormValues>({
    resolver: zodResolver(donationSurveySchema),
    defaultValues: emptySurveyAnswers(questions),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: DonationSurveyFormValues) => {
    try {
      notify.result(DIALOG_TITLE, await save.mutateAsync(toDonationSurveyInput(survey, values)))
      onClose()
    } catch (e) {
      notify.failure(DIALOG_TITLE, e)
    }
  }

  const handleInvalid = (errors: FieldErrors<DonationSurveyFormValues>) => { notify.error(DIALOG_TITLE, collectFieldErrorMessages(errors)) }

  const handleSubmitClick = () => { void handleSubmit(handleValid, handleInvalid)() }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgDonationSurvey"
      open
      onClose={onClose}
      title={DIALOG_TITLE}
      size="lg"
      footer={(
        <>
          <Button id="btnSubmitDonationSurvey" variant="primary" startIcon={<Icon as={Send} />} loading={isSubmitting} onClick={handleSubmitClick}>Submit</Button>
          <Button id="btnSkipDonationSurvey" variant="outline" startIcon={<Icon as={X} />} disabled={isSubmitting} onClick={onClose}>Skip</Button>
        </>
      )}
    >
      <Stack gap={4}>
        <Text id="txtDonationSurveyTitle" size="md" weight="semibold">{survey.surveyTitle}</Text>
        {questions.map((question, index) => {
          const key = idToText(question.questionId)
          return (
            <SecondaryCard key={question.questionId} id={`cardDonationSurveyQuestion${key}`} title={surveyQuestionLabel(index)}>
              <Stack gap={3}>
                <Text id={`txtDonationSurveyQuestion${key}`} weight="medium">{question.questionText}</Text>
                <Show when={question.questionType === DONATION_SURVEY_TYPES.textbox}>
                  <FormTextField
                    id={`txtDonationSurveyAnswer${key}`}
                    control={control}
                    name={`answers.${index}.answerText`}
                    label="Answer"
                    hideLabel
                    autoFocus={index === 0}
                    placeholder="Enter answer"
                    maxLength={DONATION_SURVEY_LIMITS.answerText}
                  />
                </Show>
                <Show when={question.questionType === DONATION_SURVEY_TYPES.singleChoice}>
                  <FormRadioGroup id={`rdoDonationSurveyAnswer${key}`} control={control} name={`answers.${index}.optionId`} legend="Answer" hideLegend options={surveyQuestionOptions(question)} />
                </Show>
                <Show when={question.questionType === DONATION_SURVEY_TYPES.multipleChoice}>
                  <FormCheckboxGroup id={`chkDonationSurveyAnswer${key}`} control={control} name={`answers.${index}.optionIds`} legend="Answer" hideLegend options={surveyQuestionOptions(question)} />
                </Show>
              </Stack>
            </SecondaryCard>
          )
        })}
      </Stack>
    </Modal>
  )
  //#endregion
}
