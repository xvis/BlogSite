import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BlogService } from '../data/blog.service';
import { Blog } from '../data/blog.model';

@Component({
  imports: [DatePipe, ReactiveFormsModule],
  selector: 'app-blog-search-page',
  styleUrl: './blog-search-page.scss',
  templateUrl: './blog-search-page.html',
})
export class BlogSearchPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly blogService = inject(BlogService);

  protected readonly searchForm = this.formBuilder.nonNullable.group({
    category: ['', [Validators.required]],
    from: [''],
    to: [''],
  });
  protected readonly blogs = signal<Blog[]>([]);
  protected readonly isLoading = signal(false);
  protected readonly hasSearched = signal(false);
  protected readonly errorMessage = signal('');

  protected search(): void {
    this.searchForm.markAllAsTouched();
    if (this.searchForm.invalid) {
      return;
    }

    const { category, from, to } = this.searchForm.getRawValue();
    if (from && to && from > to) {
      this.searchForm.controls.to.setErrors({ dateRange: true });
      return;
    }

    this.errorMessage.set('');
    this.isLoading.set(true);
    this.hasSearched.set(true);

    this.blogService.search(category, from, to).subscribe({
      next: (blogs) => {
        this.blogs.set(blogs);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('We could not load blogs right now. Please try again.');
        this.isLoading.set(false);
      },
    });
  }
}
