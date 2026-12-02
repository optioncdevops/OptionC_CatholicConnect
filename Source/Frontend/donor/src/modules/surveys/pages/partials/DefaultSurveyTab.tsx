import { useState } from 'react'
import { ClipboardList, Eye, FilePen, Search } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { idToText } from '@app/utilities/valueConvert'
import { useDefaultSurveyEvents } from '../../hooks/useSurveys'
import type { DefaultSurveyEvent } from '../../types/Survey.types'
import { SURVEY_PATHS } from '../../utils/surveyUtils'
import { SurveyCardTile } from './SurveyCardTile'

interface DefaultSurveyTabProps {
  pageTitle: string
  /** False when the Admin may only read: no Edit Default Survey. */
  canWrite: boolean
}

/**
 * The Default Survey tab of Survey Details (legacy `survey`, tab Default Survey): Edit Default Survey opens the organisation's own default survey
 * in the editor (`/default-survey`; created on its first save; script 070 moved it from the retired SuperAdmin to each organisation's Admin), and
 * one card per event of the organisation answered with a default survey (its own, or the shared one used before), paged and searched (event
 * name) on the server, each with View (the answered details of that event).
 */
export function DefaultSurveyTab({ pageTitle, canWrite }: DefaultSurveyTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const query: PageQuery = { pageNumber: pageIndex + 1, pageSize, search: debouncedSearch.trim() || undefined }
  const { data, isLoading, isFetching, error } = useDefaultSurveyEvents(query)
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

  const handleView = (row: DefaultSurveyEvent) => { void navigate(SURVEY_PATHS.answers, { state: { surveyId: row.surveyId, eventId: row.eventId } }) }

  const handleEditDefault = () => { void navigate(SURVEY_PATHS.defaultSurvey) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <PrimaryCard
        id="cardDefaultSurveyEvents"
        title="Default Survey"
        actions={(
          <Row gap={2}>
            <InputField id="txtSearchDefaultSurveyEvents" name="txtSearchDefaultSurveyEvents" label="Search" hideLabel placeholder="Search..." startIcon={<Icon as={Search} />} value={search} onChange={(e) => { handleSearch(e.target.value) }} />
            <Show when={canWrite}>
              <Button id="btnEditDefaultSurvey" variant="primary" startIcon={<Icon as={FilePen} />} onClick={handleEditDefault}>Edit Default Survey</Button>
            </Show>
          </Row>
        )}
      >
        <Stack gap={4}>
          <Show when={isLoading}>
            <Grid cols={3}>
              <Skeleton height="lg" />
              <Skeleton height="lg" />
              <Skeleton height="lg" />
            </Grid>
          </Show>
          <Show when={!isLoading && !error && (data?.totalCount ?? 0) === 0}>
            <EmptyState icon={<Icon as={ClipboardList} size="lg" />} title="No Survey Found" description="No event of your organization has answers to the default survey yet." />
          </Show>
          <Grid cols={3}>
            {data?.items.map((row) => (
              <SurveyCardTile
                key={`${String(row.surveyId)}-${String(row.eventId)}`}
                survey={row}
                actions={(
                  <Row gap={2} wrap>
                    <Button
                      id={`btnViewDefaultSurvey${idToText(row.surveyId)}Event${idToText(row.eventId)}`}
                      size="sm"
                      variant="secondary"
                      startIcon={<Icon as={Eye} />}
                      onClick={() => { handleView(row) }}
                    >
                      View
                    </Button>
                  </Row>
                )}
              />
            ))}
          </Grid>
          <Show when={(data?.totalCount ?? 0) > 0}>
            <DataTablePagination id="tblDefaultSurveyEvents" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
          </Show>
          <Show when={isFetching && !isLoading}>
            <Skeleton height="sm" />
          </Show>
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
