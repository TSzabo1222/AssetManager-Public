import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { AuthService } from '../../services/auth.service';
import { NotificationService } from '../../services/notification.service';
import { matchesTokens, tokenize } from '../../services/search.util';
import { EmployeeService } from '../../services/employee.service';
import { Employee } from '../../services/asset.model';
import { AddEmployeeDialogComponent } from '../add-employee-dialog/add-employee-dialog.component';

@Component({
  selector: 'app-employee-list',
  standalone: true,
  imports: [CommonModule, MatTableModule, MatButtonModule, MatIconModule, MatDialogModule],
  templateUrl: './employee-list.component.html',
  styleUrl: './employee-list.component.scss'
})
export class EmployeeListComponent implements OnInit {
  employees: Employee[] = [];
  filtered: Employee[] = [];
  query = '';
  displayedColumns: string[] = ['fullName', 'email', 'department', 'position', 'hireDate', 'actions'];

  constructor(
    private employeeService: EmployeeService,
    private dialog: MatDialog,
    public auth: AuthService,
    private route: ActivatedRoute,
    private router: Router,
    private notify: NotificationService
  ) {}

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      this.query = params.get('q') ?? '';
      this.applyFilter();
    });
    this.load();
  }

  applyFilter(): void {
    const tokens = tokenize(this.query);
    this.filtered = this.employees.filter((e) =>
      matchesTokens(tokens, e.fullName, e.email, e.department, e.position)
    );
  }

  clearSearch(): void {
    this.router.navigate([], { queryParams: { q: null }, queryParamsHandling: 'merge' });
  }

  load(): void {
    this.employeeService.getAll().subscribe({
      next: (data) => {
        this.employees = data;
        this.applyFilter();
      },
      error: (err) => this.notify.error(err, 'Could not load employees.')
    });
  }

  openAddDialog(): void {
    const ref = this.dialog.open(AddEmployeeDialogComponent);
    ref.afterClosed().subscribe((newEmployee) => {
      if (!newEmployee) return;
      this.employeeService.create(newEmployee).subscribe({
        next: () => this.load(),
        error: (err) => this.notify.error(err, 'The employee could not be created.')
      });
    });
  }

  openEditDialog(employee: Employee): void {
    const ref = this.dialog.open(AddEmployeeDialogComponent, { data: employee });
    ref.afterClosed().subscribe((updated) => {
      if (!updated) return;
      this.employeeService.update(employee.id, { ...updated, id: employee.id }).subscribe({
        next: () => this.load(),
        error: (err) => this.notify.error(err, 'The employee could not be updated.')
      });
    });
  }

  deleteEmployee(employee: Employee): void {
    if (!confirm(`Delete "${employee.fullName}"? This cannot be undone.`)) return;
    this.employeeService.delete(employee.id).subscribe({
      next: () => this.load(),
      error: (err) => this.notify.error(err, 'The employee could not be deleted.')
    });
  }
}