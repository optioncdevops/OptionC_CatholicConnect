import type { ReactNode } from 'react'
import { MultiSelect, Select, TextField } from '@app/components/form'
import { FilterAction, FilterBar } from '@app/components/layout'
import type { EffectiveReportFilters, ReportFilterErrors, ReportFilterKind, ReportFilterValues, ReportOptionLists } from '../../types/SchoolReport.types'
import { DISABLED_TYPE_OPTIONS, MEAL_TYPE_OPTIONS, PROFILE_TYPE_OPTIONS, REPORT_FILTER_LIMITS, STUDENT_TYPE_OPTIONS, TRANSPORTATION_TYPE_OPTIONS } from '../../validators/SchoolReport.validator'

export interface ReportFilterBarProps {
  filters: readonly ReportFilterKind[]
  /** The values with their defaults filled in (what the controls show). */
  values: EffectiveReportFilters
  errors: ReportFilterErrors
  lists: ReportOptionLists
  /** The shared lists, the school's terms and grades, and the school's staff are loading. */
  loadingOptions: boolean
  loadingSchoolOptions: boolean
  loadingStaff: boolean
  onChange: (patch: Partial<ReportFilterValues>) => void
  onSchoolChange: (schoolId: string) => void
  /** The Run and Download buttons. */
  actions: ReactNode
}

/** The filter row of a report screen (no card around it, diocese app rule F-28): the controls of the report's filters, then its buttons. */
export function ReportFilterBar({ filters, values, errors, lists, loadingOptions, loadingSchoolOptions, loadingStaff, onChange, onSchoolChange, actions }: ReportFilterBarProps) {
  //#region Functions
  const has = (kind: ReportFilterKind) => filters.includes(kind)
  //#endregion

  //#region Render
  return (
    <FilterBar>
      {has('school') ? (
        <Select id="ddlSchool" label="School" placeholder="Select school" required clearable={false} options={lists.schools} value={values.schoolId} onChange={(value) => { onSchoolChange(value ?? '') }} loading={loadingOptions} error={errors.schoolId} />
      ) : null}
      {has('singleSchool') ? (
        <Select id="ddlSchool" label="School" placeholder="Select school" required clearable={false} options={lists.singleSchools} value={values.schoolId} onChange={(value) => { onSchoolChange(value ?? '') }} loading={loadingOptions} error={errors.schoolId} />
      ) : null}
      {has('schoolOrGroup') ? (
        <Select id="ddlSchoolOrGroup" label="School Or School Group" placeholder="Select school or school group" required clearable={false} options={lists.schoolsAndGroups} value={values.orgOrGroupId} onChange={(value) => { onChange({ orgOrGroupId: value ?? '' }) }} loading={loadingOptions} error={errors.orgOrGroupId} />
      ) : null}
      {has('reportDate') ? (
        <TextField id="dtpReportDate" type="date" label="Report Date" placeholder="Select report date" required value={values.reportDate} onChange={(event) => { onChange({ reportDate: event.target.value }) }} error={errors.reportDate} />
      ) : null}
      {has('dateRange') ? (
        <>
          <TextField id="dtpStartDate" type="date" label="Start Date" placeholder="Select start date" required value={values.startDate} onChange={(event) => { onChange({ startDate: event.target.value }) }} error={errors.startDate} />
          <TextField id="dtpEndDate" type="date" label="End Date" placeholder="Select end date" required value={values.endDate} onChange={(event) => { onChange({ endDate: event.target.value }) }} error={errors.endDate} />
        </>
      ) : null}
      {has('year') ? (
        <Select id="ddlYear" label="Year" placeholder="Select year" required clearable={false} options={lists.years} value={values.year} onChange={(value) => { onChange({ year: value ?? '' }) }} loading={loadingOptions} error={errors.year} />
      ) : null}
      {has('gradeLevels') ? (
        <MultiSelect id="ddlGradeLevels" label="Grade Levels" placeholder="Select grade levels" required options={lists.gradeLevels} value={values.gradeLevels} onChange={(value) => { onChange({ gradeLevels: value }) }} loading={loadingOptions} error={errors.gradeLevels} />
      ) : null}
      {has('gradeRange') ? (
        <>
          <TextField id="txtMinGrade" label="Min Grade" placeholder="Enter min grade" required inputMode="decimal" maxLength={REPORT_FILTER_LIMITS.gradeTextLength} value={values.minGrade} onChange={(event) => { onChange({ minGrade: event.target.value }) }} error={errors.minGrade} />
          <TextField id="txtMaxGrade" label="Max Grade" placeholder="Enter max grade" required inputMode="decimal" maxLength={REPORT_FILTER_LIMITS.gradeTextLength} value={values.maxGrade} onChange={(event) => { onChange({ maxGrade: event.target.value }) }} error={errors.maxGrade} />
        </>
      ) : null}
      {has('term') ? (
        <Select id="ddlTerm" label="Term" placeholder="Select term" required clearable={false} options={lists.terms} value={values.termId} onChange={(value) => { onChange({ termId: value ?? '' }) }} loading={loadingSchoolOptions} disabled={values.schoolId === ''} error={errors.termId} />
      ) : null}
      {has('schoolGradeLevels') ? (
        <MultiSelect id="ddlSchoolGradeLevels" label="Grade Levels" placeholder="Select grade levels" required options={lists.schoolGradeLevels} value={values.schoolGradeLevels} onChange={(value) => { onChange({ schoolGradeLevels: value }) }} loading={loadingSchoolOptions} disabled={values.schoolId === ''} error={errors.schoolGradeLevels} />
      ) : null}
      {has('transportationType') ? (
        <Select id="ddlTransportationType" label="Transportation Type" placeholder="Select transportation type" required clearable={false} options={[...TRANSPORTATION_TYPE_OPTIONS]} value={values.transportationType} onChange={(value) => { onChange({ transportationType: value ?? '' }) }} error={errors.transportationType} />
      ) : null}
      {has('mealType') ? (
        <Select id="ddlMealType" label="Meal Type" placeholder="Select meal type" required clearable={false} options={[...MEAL_TYPE_OPTIONS]} value={values.mealType} onChange={(value) => { onChange({ mealType: value ?? '' }) }} error={errors.mealType} />
      ) : null}
      {has('monthCount') ? (
        <TextField id="txtMonthsBack" label="Months Back" placeholder="Enter months back" required inputFormat="digits" maxLength={REPORT_FILTER_LIMITS.monthCountTextLength} value={values.monthCount} onChange={(event) => { onChange({ monthCount: event.target.value }) }} error={errors.monthCount} />
      ) : null}
      {has('profile') ? (
        <>
          <Select id="ddlProfileSection" label="Profile Section" placeholder="Select profile section" required clearable={false} options={[...PROFILE_TYPE_OPTIONS]} value={values.profileType} onChange={(value) => { onChange({ profileType: value ?? '' }) }} error={errors.profileType} />
          <Select id="ddlStudentGroup" label="Group" placeholder="Select group" required clearable={false} options={[...STUDENT_TYPE_OPTIONS]} value={values.studentType} onChange={(value) => { onChange({ studentType: value ?? '' }) }} error={errors.studentType} />
          <Select id="ddlIncludeDisabledUsers" label="Include Disabled Users" placeholder="Select include disabled users" required clearable={false} options={[...DISABLED_TYPE_OPTIONS]} value={values.disabledType} onChange={(value) => { onChange({ disabledType: value ?? '' }) }} error={errors.disabledType} />
        </>
      ) : null}
      {has('staff') ? (
        <MultiSelect id="ddlStaffMembers" label="Staff Members" placeholder="Select staff members" required options={lists.staff} value={values.staffIds} onChange={(value) => { onChange({ staffIds: value }) }} loading={loadingStaff} disabled={values.schoolId === ''} error={errors.staffIds} />
      ) : null}
      <FilterAction>{actions}</FilterAction>
    </FilterBar>
  )
  //#endregion
}
