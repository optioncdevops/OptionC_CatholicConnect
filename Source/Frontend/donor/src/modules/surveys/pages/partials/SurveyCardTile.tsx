import type { ReactNode } from 'react'
import { Stack, Text } from '@app/components/layout'
import { SecondaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import { SurveyImageTile } from '../../components/SurveyImageTile'
import type { SurveyCardBase } from '../../types/Survey.types'

interface SurveyCardTileProps {
  survey: SurveyCardBase
  /** The buttons of the card (Edit, Delete, View). */
  actions: ReactNode
}

/** One survey card (legacy survey card): the image, the Survey Title, the Event Name and the card's buttons. */
export function SurveyCardTile({ survey, actions }: SurveyCardTileProps) {
  //#region Functions
  const key = `${idToText(survey.surveyId)}Event${idToText(survey.eventId)}`
  //#endregion

  //#region Render
  return (
    <SecondaryCard id={`cardSurvey${key}`} title={survey.surveyTitle}>
      <Stack gap={3}>
        <SurveyImageTile surveyId={survey.surveyId} hasImage={survey.hasImage} caption={survey.surveyTitle} idSuffix={`Event${idToText(survey.eventId)}`} />
        <Text id={`txtSurveyEvent${key}`} tone="muted">{`Event Name: ${survey.eventName || '-'}`}</Text>
        {actions}
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
