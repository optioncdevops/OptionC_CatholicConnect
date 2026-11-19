import { useState } from 'react'
import { ClipboardList, Eye, Pencil, Plus, Search, Send, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { TextField } from '@app/components/form'
import { FilterBar, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { idToText } from '@app/utilities/valueConvert'
import { useDeleteSurvey, useSurveyList } from '../../hooks/useSurveys'
import type { SurveyListQuery, SurveySummary } from '../../types/Survey.types'
import { SURVEY_PATHS } from '../../utils/surveyUtils'
import { SendSurveyModal } from './SendSurveyModal'
import { SurveyCardTile } from './SurveyCardTile'

interface EventSurveysTabProps {
  canWrite: boolean
  pageTitle: string
}

/** The note of the legacy page: a survey with answers cannot be deleted (the server refuses it too). */
const DELETE_NOTE = 'Surveys Once Responded Cannot Be Deleted.'

/**
 * The Survey tab of Survey Details (legacy `survey`, tab Survey): a Create Survey card, then the organisation's event surveys as cards, paged and
 * searched (title) on the server. Each card has Edit, Delete (only while no donor answered it, after a confirmation), View (the answered details) and Send Survey (the donors and groups to send it to).
 */
export function EventSurveysTab({ canWrite, pageTitle }: EventSurveysTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteSurvey()
  //#endregion

  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const [search, setSearch] = useState('')
  const [toDelete, setToDelete] = useState<SurveySummary | null>(null)
  const [toSend, setToSend] = useState<SurveySummary | null>(null)
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const query: SurveyListQuery = { pageNumber: pageIndex + 1, pageSize, search: debouncedSearch.trim() || undefined, sortBy: 'created', sortDescending: true }
  const { data, isLoading, isFetching, error } = useSurveyList(query)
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

  const handleCreate = () => { void navigate(SURVEY_PATHS.editor) }

  const handleEdit = (survey: SurveySummary) => { void navigate(SURVEY_PATHS.editor, { state: { surveyId: survey.surveyId } }) }

  const handleView = (survey: SurveySummary) => { void navigate(SURVEY_PATHS.answers, { state: { surveyId: survey.surveyId } }) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.surveyId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <TextField id="txtSearchSurveys" label="Search" placeholder="Search by survey title..." startIcon={<Icon as={Search} />} value={search} onChange={(e) => { handleSearch(e.target.value) }} />
      </FilterBar>
      <Text id="txtSurveyDeleteNote" tone="muted">{DELETE_NOTE}</Text>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <PrimaryCard id="cardEventSurveys" title="Surveys">
        <Stack gap={4}>
          <Grid cols={3}>
            <Show when={canWrite}>
              <SecondaryCard id="cardCreateSurvey" title="Create Survey">
                <Stack gap={3} align="center">
                  <Icon as={ClipboardList} size="xl" />
                  <Text id="txtCreateSurveyHint" tone="muted">Build a new survey for one of your events.</Text>
                  <Button id="btnCreateSurvey" variant="primary" startIcon={<Icon as={Plus} />} onClick={handleCreate}>Create Survey</Button>
                </Stack>
              </SecondaryCard>
            </Show>
            <Show when={isLoading}>
              <Skeleton height="lg" />
              <Skeleton height="lg" />
            </Show>
            {data?.items.map((survey) => {
              const key = idToText(survey.surveyId)
              return (
                <SurveyCardTile
                  key={survey.surveyId}
                  survey={survey}
                  actions={(
                    <Row gap={2} wrap>
                      <Show when={canWrite}>
                        <Button id={`btnEditSurvey${key}`} size="sm" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { handleEdit(survey) }}>Edit</Button>
                      </Show>
                      <Show when={canWrite && survey.canDelete}>
                        <Button id={`btnDeleteSurvey${key}`} size="sm" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(survey) }}>Delete</Button>
                      </Show>
                      <Button id={`btnViewSurvey${key}`} size="sm" variant="secondary" startIcon={<Icon as={Eye} />} onClick={() => { handleView(survey) }}>View</Button>
                      <Show when={canWrite}>
                        <Button id={`btnSendSurvey${key}`} size="sm" variant="outline" startIcon={<Icon as={Send} />} onClick={() => { setToSend(survey) }}>Send Survey</Button>
                      </Show>
                    </Row>
                  )}
                />
              )
            })}
          </Grid>
          <Show when={(data?.totalCount ?? 0) > 0}>
            <DataTablePagination id="tblSurveys" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
          </Show>
          <Show when={isFetching && !isLoading}>
            <Skeleton height="sm" />
          </Show>
        </Stack>
      </PrimaryCard>
      <ConfirmDialog
        id="dlgDeleteSurvey"
        open={toDelete !== null}
        title="Delete Survey"
        message="Are You Sure To Delete The Survey?"
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <SendSurveyModal survey={toSend} pageTitle={pageTitle} onClose={() => { setToSend(null) }} />
    </Stack>
  )
  //#endregion
}
