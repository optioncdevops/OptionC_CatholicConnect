import { useState } from 'react'
import { ClipboardList, Eye, Home, Search } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { FilterBar, Grid, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { idToText } from '@app/utilities/valueConvert'
import { useMySurveys } from '../hooks/useSurveys'
import type { AnsweredSurvey } from '../types/Survey.types'
import { SURVEY_PATHS } from '../utils/surveyUtils'
import { SurveyCardTile } from './partials/SurveyCardTile'

const PAGE_TITLE = 'Survey'

/**
 * Survey (`/surveys` for a Donor, menu 308; legacy `donor-survey-details`): the surveys the donor answered, as cards with the image, the title
 * and the event, paged and searched (title) on the server; View opens his answers read only. None -> the legacy empty state with Back To Home.
 */
export default function DonorSurveyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const query: PageQuery = { pageNumber: pageIndex + 1, pageSize, search: debouncedSearch.trim() || undefined, sortBy: 'event' }
  const { data, isLoading, isFetching, error } = useMySurveys(query)
  const isEmpty = !isLoading && !error && (data?.totalCount ?? 0) === 0
  //#endregion

  //#region Handlers
  const handleSearch = (value: string) => {
    setSearch(value)
    setPageIndex(0)
  }

  const handlePageSize = (value: number) => {
    setPageSize(value)
    setPageIndex(0)
  }

  const handleView = (survey: AnsweredSurvey) => {
    void navigate(SURVEY_PATHS.response, { state: { surveyId: survey.surveyId, eventId: survey.eventId, readOnly: true } })
  }

  const handleHome = () => { void navigate(SURVEY_PATHS.dashboard) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <FilterBar>
        <InputField id="txtSearchMySurveys" name="txtSearchMySurveys" label="Search" placeholder="Search..." startIcon={<Icon as={Search} />} value={search} onChange={(e) => { handleSearch(e.target.value) }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <SecondaryCard id="cardMySurveys" title="Answered Surveys">
        <Stack gap={4}>
          <Show when={isLoading}>
            <Grid cols={3}>
              <Skeleton height="lg" />
              <Skeleton height="lg" />
              <Skeleton height="lg" />
            </Grid>
          </Show>
          <Show when={isEmpty}>
            <EmptyState
              icon={<Icon as={ClipboardList} size="lg" />}
              title="You Don't Have Any Survey At This Moment"
              action={<Button id="btnBackToHome" variant="outline" startIcon={<Icon as={Home} />} onClick={handleHome}>Back To Home</Button>}
            />
          </Show>
          <Grid cols={3}>
            {data?.items.map((survey) => (
              <SurveyCardTile
                key={`${String(survey.surveyId)}-${String(survey.eventId)}`}
                survey={survey}
                actions={(
                  <Row gap={2} wrap>
                    <Button
                      id={`btnViewMySurvey${idToText(survey.surveyId)}Event${idToText(survey.eventId)}`}
                      size="sm"
                      variant="secondary"
                      startIcon={<Icon as={Eye} />}
                      onClick={() => { handleView(survey) }}
                    >
                      View
                    </Button>
                  </Row>
                )}
              />
            ))}
          </Grid>
          <Show when={(data?.totalCount ?? 0) > 0}>
            <DataTablePagination id="tblMySurveys" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
          </Show>
          <Show when={isFetching && !isLoading}>
            <Skeleton height="sm" />
          </Show>
        </Stack>
      </SecondaryCard>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
