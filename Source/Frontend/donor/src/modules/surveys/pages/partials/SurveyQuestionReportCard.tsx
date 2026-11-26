import { useState } from 'react'
import { Filter } from '@app/components/icons/fontAwesome'
import { NativeSelect } from '@app/components/form'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Icon, SecondaryCard } from '@app/components/ui'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { ReportQuestion, SurveyReportFilter } from '../../types/Survey.types'
import { ALL_VALUE, reportOptionOptions, reportQuestionTitle } from '../../utils/surveyUtils'
import { isChoiceType } from '../../validators/Survey.validator'
import { SurveyRespondentsTable } from './SurveyRespondentsTable'

interface SurveyQuestionReportCardProps {
  pageTitle: string
  filter: SurveyReportFilter
  question: ReportQuestion
  /** The position of the question in the survey (its number). */
  index: number
}

/**
 * One question of the survey report (legacy per-question block): its number and text, the Options filter of a choice question (All + its
 * options; the legacy `fetch-options-values`) and the respondents with their answers (Name, Answer), paged on the server.
 */
export function SurveyQuestionReportCard({ pageTitle, filter, question, index }: SurveyQuestionReportCardProps) {
  //#region States
  const [optionId, setOptionId] = useState<string>(ALL_VALUE)
  const key = idToText(question.questionId)
  //#endregion

  //#region Render
  return (
    <SecondaryCard id={`cardReportQuestion${key}`} title={reportQuestionTitle(index)}>
      <Stack gap={3}>
        <Row gap={2} wrap>
          <Text id={`txtReportQuestion${key}`} weight="medium">{question.questionText}</Text>
          <Show when={question.isRemoved}>
            <Badge tone="warning">Removed</Badge>
          </Show>
        </Row>
        <Show when={isChoiceType(question.questionType)}>
          <NativeSelect
            id={`filterReportOption${key}`}
            label="Options"
            startIcon={<Icon as={Filter} />}
            options={reportOptionOptions(question)}
            value={optionId}
            onChange={(e) => { setOptionId(e.target.value) }}
          />
        </Show>
        <SurveyRespondentsTable
          key={optionId}
          id={`tblReportQuestion${key}`}
          pageTitle={pageTitle}
          filter={filter}
          question={question}
          optionId={toPositiveInt(optionId)}
          showEvent={false}
        />
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
