import { useState } from 'react'
import { Select } from '@app/components/formControls'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, SecondaryCard } from '@app/components/ui'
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
          {/* The width of one filter field (a quarter of the row on a large screen, the full width on a phone), not the whole card: the options are short words (owner request 2026-12-07). */}
          <Grid cols={4}>
            <Select
              id={`filterReportOption${key}`}
              label="Options"
              placeholder="All"
              searchable={false}
              options={reportOptionOptions(question)}
              value={optionId}
              onChange={(value) => { setOptionId(value ?? '') }}
            />
          </Grid>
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
